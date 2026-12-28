using Acme.MyProject.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using static Acme.MyProject.Entities.Enum;
using A = Acme.MyProject.AccountCodes;

namespace Acme.MyProject
{
    // The entry rule for every event, in one place. Every method does nothing until the opening entry exists.
    public class JournalPoster : ITransientDependency
    {
        private readonly JournalRecorder _journal;
        private readonly IRepository<Order, int> _orderRepository;
        private readonly IRepository<OrderProduct, int> _orderProductRepository;
        private readonly IRepository<CostConsumption, int> _consumptionRepository;
        private readonly IRepository<JournalEntry, int> _entryRepository;
        private bool? _started;

        public JournalPoster(
            JournalRecorder journal,
            IRepository<Order, int> orderRepository,
            IRepository<OrderProduct, int> orderProductRepository,
            IRepository<CostConsumption, int> consumptionRepository,
            IRepository<JournalEntry, int> entryRepository)
        {
            _journal = journal;
            _orderRepository = orderRepository;
            _orderProductRepository = orderProductRepository;
            _consumptionRepository = consumptionRepository;
            _entryRepository = entryRepository;
        }

        // ---------------- purchases and suppliers ----------------

        public async Task PostPurchaseAsync(Purchase p)
        {
            if (!await StartedAsync()) return;
            await _journal.PostAsync(p.Date, $"Purchase #{p.Id}", JournalSource.Purchase, p.Id, new[]
            {
        Dr(A.Inventory, p.Subtotal),
        Dr(A.VatInput, p.VatAmount),
        Cr(A.AccountsPayable, p.Total, JournalPartyType.Supplier, p.SupplierId.ToString())
    });
        }

        // a down payment and a later debt payment both become a payment entry
        public async Task PostSupplierPaymentAsync(SupplierPayment pay)
        {
            if (!await StartedAsync()) return;
            var description = pay.Type == SupplierPaymentType.DownPayment
                ? $"Down payment, purchase #{pay.PurchaseId}"
                : $"Debt payment, supplier #{pay.SupplierId}";
            await _journal.PostAsync(pay.Date, description, JournalSource.SupplierPayment, pay.Id, new[]
            {
        Dr(A.AccountsPayable, pay.Amount, JournalPartyType.Supplier, pay.SupplierId.ToString()),
        Cr(A.Cash, pay.Amount)
    });
        }

        // ---------------- orders ----------------

        // paid with the wallet: the money moves from the customer's wallet to "prepayments" until the order is accepted
        public async Task PostCheckoutAsync(int orderId)
        {
            if (!await StartedAsync()) return;
            var order = await _orderRepository.GetAsync(orderId);
            if (order.Payment != PaymentMethods.Wallet) return;
            var (gross, _) = await OrderAmountsAsync(orderId);
            await _journal.PostAsync(DateTime.Now, $"Wallet payment, order #{orderId}", JournalSource.OrderPlaced, orderId, new[]
            {
                Dr(A.CustomerWallets, gross, JournalPartyType.Client, order.UserId.ToString()),
                Cr(A.CustomerPrepayments, gross)
            });
        }

        // accepted: the sale, the VAT inside it, and the cost of the units that left
        public async Task PostSaleAsync(int orderId)
        {
            if (!await StartedAsync()) return;
            var order = await _orderRepository.GetAsync(orderId);
            var (gross, vat) = await OrderAmountsAsync(orderId);
            var cost = await OrderCostAsync(orderId, false);

            JournalLineDraft debit;
            if (order.Payment == PaymentMethods.Wallet)
            {
                debit = Dr(A.CustomerPrepayments, gross);
            }
            else if (order.DeliveryAgentId != null && order.Payment == PaymentMethods.CashOnDelivery)
            {
                debit = Dr(A.DelegateReceivable, gross, JournalPartyType.Delegate, order.DeliveryAgentId.ToString());
            }
            else
            {
                debit = Dr(A.Cash, gross);              // Visa, or cash on delivery through a carrier
            }

            await _journal.PostAsync(DateTime.Now, $"Sale, order #{orderId}", JournalSource.Sale, orderId, new[]
            {
                debit,
                Cr(A.Sales, gross - vat, JournalPartyType.Client, order.UserId.ToString()),
                Cr(A.VatPayable, vat),
                Dr(A.CostOfGoodsSold, cost),
                Cr(A.Inventory, cost)
            });
        }

        // a pending order rejected: only wallet orders hold money
        public async Task PostRejectedAsync(int orderId)
        {
            if (!await StartedAsync()) return;
            var order = await _orderRepository.GetAsync(orderId);
            if (order.Payment != PaymentMethods.Wallet) return;
            var (gross, _) = await OrderAmountsAsync(orderId);
            await _journal.PostAsync(DateTime.Now, $"Order rejected, order #{orderId}", JournalSource.OrderRejected, orderId, new[]
            {
                Dr(A.CustomerPrepayments, gross),
                Cr(A.CustomerWallets, gross, JournalPartyType.Client, order.UserId.ToString())
            });
        }

        // a failed delivery undoes the sale and puts the units back at their cost
        public async Task PostFailedDeliveryAsync(int orderId)
        {
            if (!await StartedAsync()) return;
            var order = await _orderRepository.GetAsync(orderId);
            var (gross, vat) = await OrderAmountsAsync(orderId);
            var legacy = !await SaleBookedAsync(orderId);
            var restored = await OrderCostAsync(orderId, true);

            string creditAccount;
            var party = JournalPartyType.None;
            string? key = null;
            if (order.Payment == PaymentMethods.Wallet)
            {
                creditAccount = A.CustomerWallets; party = JournalPartyType.Client; key = order.UserId.ToString();
            }
            else if (order.Payment == PaymentMethods.Visa)
            {
                creditAccount = A.Cash;                 // the manual refund
            }
            else
            {
                creditAccount = A.DelegateReceivable; party = JournalPartyType.Delegate; key = order.DeliveryAgentId?.ToString();
            }

            var lines = ReversalLines(legacy, A.Sales, gross, vat, restored);
            lines.Add(Cr(creditAccount, gross, party, key));
            await _journal.PostAsync(DateTime.Now, $"Failed delivery, order #{orderId}",
                JournalSource.FailedDelivery, orderId, lines);
        }

        // an accepted return: the refund goes to the customer's wallet, the units go back to stock
        public async Task PostReturnAsync(ReturnRequest r)
        {
            if (!await StartedAsync()) return;
            var (gross, vat) = await OrderAmountsAsync(r.OrderId);
            var legacy = !await SaleBookedAsync(r.OrderId);
            var restored = await OrderCostAsync(r.OrderId, true);

            var lines = ReversalLines(legacy, A.SalesReturns, gross, vat, restored);
            lines.Add(Cr(A.CustomerWallets, gross, JournalPartyType.Client, r.UserId.ToString()));
            await _journal.PostAsync(DateTime.Now, $"Return, order #{r.OrderId}", JournalSource.Return, r.Id, lines);
        }

        // ---------------- delegates and fees ----------------

        public async Task PostHandoverAsync(AgentHandover h)
        {
            if (!await StartedAsync()) return;
            await _journal.PostAsync(h.Date, $"Cash handover, delegate #{h.DeliveryAgentId}", JournalSource.Handover, h.Id, new[]
            {
                Dr(A.Cash, h.Amount),
                Cr(A.DelegateReceivable, h.Amount, JournalPartyType.Delegate, h.DeliveryAgentId.ToString())
            });
        }

        public async Task PostTripFeeEarnedAsync(int orderId)
        {
            if (!await StartedAsync()) return;
            var order = await _orderRepository.GetAsync(orderId);
            if (order.TripFee <= 0) return;
            var (party, key) = order.DeliveryAgentId != null
                ? (JournalPartyType.Delegate, order.DeliveryAgentId.ToString())
                : (JournalPartyType.Carrier, order.CarrierId.ToString());
            await _journal.PostAsync(order.TripFeeDate ?? DateTime.Now, $"Trip fee, order #{orderId}",
                JournalSource.TripFeeEarned, orderId, new[]
                {
                    Dr(A.TripFeeExpense, order.TripFee),
                    Cr(A.AccruedTripFees, order.TripFee, party, key)
                });
        }

        public async Task PostTripFeeSettledAsync(TripFeeSettlement s)
        {
            if (!await StartedAsync()) return;
            var (party, key) = s.DeliveryAgentId != null
                ? (JournalPartyType.Delegate, s.DeliveryAgentId.ToString())
                : (JournalPartyType.Carrier, s.CarrierId.ToString());
            await _journal.PostAsync(s.Date, $"Trip fees paid {s.Month}/{s.Year}", JournalSource.TripFeeSettled, s.Id, new[]
            {
                Dr(A.AccruedTripFees, s.Amount, party, key),
                Cr(A.Cash, s.Amount)
            });
        }

        // ---------------- manual entries, stock, VAT ----------------

        public async Task PostManualAsync(FinanceEntry e)
        {
            if (!await StartedAsync()) return;
            if (e.Category == FinanceCategory.ManualRevenue)
            {
                await _journal.PostAsync(e.Date, e.Description ?? "Manual revenue", JournalSource.ManualRevenue, e.Id,
                    new[] { Dr(A.Cash, e.Amount), Cr(A.OtherRevenue, e.Amount) });
            }
            else if (e.Category == FinanceCategory.ManualExpense)
            {
                await _journal.PostAsync(e.Date, e.Description ?? "Manual expense", JournalSource.ManualExpense, e.Id,
                    new[] { Dr(A.OtherExpenses, e.Amount), Cr(A.Cash, e.Amount) });
            }
        }

        // stock that appears with no purchase (a new product with a quantity, or "Create opening costs"): the owner's stock
        public async Task PostOpeningStockAsync(int layerId, int value)
        {
            if (!await StartedAsync()) return;
            await _journal.PostAsync(DateTime.Now, "Stock without a purchase", JournalSource.OpeningStock, layerId,
                new[] { Dr(A.Inventory, value), Cr(A.OwnerCapital, value) });
        }

        public async Task PostStockGainAsync(int value)
        {
            if (!await StartedAsync()) return;
            await _journal.PostAsync(DateTime.Now, "Stocktake gain", JournalSource.StocktakeGain, null,
                new[] { Dr(A.Inventory, value), Cr(A.InventoryAdjustments, value) });
        }

        public async Task PostStockLossAsync(int cost)
        {
            if (!await StartedAsync()) return;
            await _journal.PostAsync(DateTime.Now, "Stocktake loss", JournalSource.StocktakeLoss, null,
                new[] { Dr(A.InventoryAdjustments, cost), Cr(A.Inventory, cost) });
        }

        public async Task PostVatSettlementAsync(VatSettlement s)
        {
            if (!await StartedAsync()) return;
            // the VAT on sales is cleared, the VAT paid on purchases (plus any credit brought forward) is used up,
            // a leftover credit is put back as input VAT, and the difference is paid in cash
            await _journal.PostAsync(s.Date, $"VAT return {s.Month}/{s.Year}", JournalSource.VatSettlement, s.Id, new[]
            {
                Dr(A.VatPayable, s.OutputVat),
                Cr(A.VatInput, s.InputVat + s.CreditBroughtForward),
                Dr(A.VatInput, s.CreditCarriedForward),
                Cr(A.Cash, s.NetPaid)
            });
        }

        // ---------------- helpers ----------------

        private Task<bool> SaleBookedAsync(int orderId)
            => _entryRepository.AnyAsync(e => e.Source == JournalSource.Sale && e.SourceId == orderId);

        // Orders accepted before the books started have no sale entry. Undoing them is booked against owner capital,
        // so the ledger stays in step with the system without inventing revenue.
        private static List<JournalLineDraft> ReversalLines(bool legacy, string revenueAccount, int gross, int vat, int restoredCost)
        {
            var lines = new List<JournalLineDraft>();
            if (legacy)
            {
                lines.Add(Dr(A.OwnerCapital, gross));
                lines.Add(Dr(A.Inventory, restoredCost));
                lines.Add(Cr(A.OwnerCapital, restoredCost));
            }
            else
            {
                lines.Add(Dr(revenueAccount, gross - vat));
                lines.Add(Dr(A.VatPayable, vat));
                lines.Add(Dr(A.Inventory, restoredCost));
                lines.Add(Cr(A.CostOfGoodsSold, restoredCost));
            }
            return lines;
        }

        private async Task<(int Gross, int Vat)> OrderAmountsAsync(int orderId)
        {
            var query = await _orderProductRepository.GetQueryableAsync();
            var lines = await query.Where(p => p.OrderId == orderId)
                .Select(p => new { p.price, p.quantity }).ToListAsync();
            int gross = 0, vat = 0;
            foreach (var l in lines)
            {
                var g = l.price * l.quantity;
                gross += g;
                vat += VatMath.VatIn(g);                // the same rounding as the reports
            }
            return (gross, vat);
        }

        private async Task<int> OrderCostAsync(int orderId, bool reversed)
        {
            var query = await _consumptionRepository.GetQueryableAsync();
            return (int)(await query.Where(c => c.OrderId == orderId && c.Reversed == reversed)
                .SumAsync(c => (long?)((long)c.Quantity * c.UnitCost)) ?? 0);
        }

        private async Task<bool> StartedAsync() => _started ??= await _journal.IsStartedAsync();

        private static JournalLineDraft Dr(string code, int amount, JournalPartyType party = JournalPartyType.None, string? key = null)
            => JournalLineDraft.Dr(code, amount, party, key);

        private static JournalLineDraft Cr(string code, int amount, JournalPartyType party = JournalPartyType.None, string? key = null)
            => JournalLineDraft.Cr(code, amount, party, key);
    }
}