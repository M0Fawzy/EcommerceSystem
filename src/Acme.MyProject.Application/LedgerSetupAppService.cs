using Acme.MyProject.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject
{
    [Authorize(Roles = "admin")]
    public class LedgerSetupAppService : ApplicationService, ILedgerSetupAppService
    {
        private readonly IRepository<FinanceEntry, int> _financeRepository;
        private readonly IRepository<CostLayer, int> _layerRepository;
        private readonly IRepository<Order, int> _orderRepository;
        private readonly IRepository<AgentHandover, int> _handoverRepository;
        private readonly IRepository<Purchase, int> _purchaseRepository;
        private readonly IRepository<SupplierPayment, int> _paymentRepository;
        private readonly IRepository<Wallet, int> _walletRepository;
        private readonly IRepository<JournalEntry, int> _entryRepository;
        private readonly JournalRecorder _journal;

        public LedgerSetupAppService(
            IRepository<FinanceEntry, int> financeRepository,
            IRepository<CostLayer, int> layerRepository,
            IRepository<Order, int> orderRepository,
            IRepository<AgentHandover, int> handoverRepository,
            IRepository<Purchase, int> purchaseRepository,
            IRepository<SupplierPayment, int> paymentRepository,
            IRepository<Wallet, int> walletRepository,
            IRepository<JournalEntry, int> entryRepository,
            JournalRecorder journal)
        {
            _financeRepository = financeRepository;
            _layerRepository = layerRepository;
            _orderRepository = orderRepository;
            _handoverRepository = handoverRepository;
            _purchaseRepository = purchaseRepository;
            _paymentRepository = paymentRepository;
            _walletRepository = walletRepository;
            _entryRepository = entryRepository;
            _journal = journal;
        }

        public async Task<OpeningProposalDto> GetProposalAsync()
        {
            var opening = await _entryRepository.FindAsync(e => e.Source == JournalSource.Opening);
            return new OpeningProposalDto
            {
                Figures = await ComputeFiguresAsync(),
                Started = opening != null,
                StartedOn = opening?.Date
            };
        }

        public async Task PostOpeningAsync(PostOpeningDto input)
        {
            if (await _journal.IsStartedAsync())
            {
                throw new UserFriendlyException("The books were already started");
            }
            if (input.VatInput < 0 || input.VatPayable < 0)
            {
                throw new UserFriendlyException("VAT amounts cannot be negative");
            }

            var f = await ComputeFiguresAsync();
            // a negative balance (for example an overdrawn cash book) goes on the other side
            var lines = new List<JournalLineDraft>
{
    Side(AccountCodes.Cash, f.Cash, true),
    Side(AccountCodes.CustomerPrepayments, f.CustomerPrepayments, false),
    Side(AccountCodes.Inventory, f.Inventory, true),
    Side(AccountCodes.DelegateReceivable, f.DelegateReceivable, true),
    Side(AccountCodes.VatInput, input.VatInput, true),
    Side(AccountCodes.AccountsPayable, f.AccountsPayable, false),
    Side(AccountCodes.CustomerWallets, f.CustomerWallets, false),
    Side(AccountCodes.AccruedTripFees, f.AccruedTripFees, false),
    Side(AccountCodes.VatPayable, input.VatPayable, false)
};

            // owner capital is what is left: assets minus liabilities
            var diff = lines.Sum(l => (long)l.Debit) - lines.Sum(l => (long)l.Credit);
            lines.Add(diff >= 0
                ? JournalLineDraft.Cr(AccountCodes.OwnerCapital, (int)diff)
                : JournalLineDraft.Dr(AccountCodes.OwnerCapital, (int)-diff));

            await _journal.PostAsync(DateTime.Now, "Opening balances", JournalSource.Opening, 1, lines);
        }

        public async Task<List<TieOutRowDto>> GetTieOutAsync()
        {
            if (!await _journal.IsStartedAsync())
            {
                return new List<TieOutRowDto>();
            }
            var f = await ComputeFiguresAsync();
            return new List<TieOutRowDto>
{
    new() { Account = "Cash vs cash book", Ledger = await _journal.GetBalanceAsync(AccountCodes.Cash), System = f.Cash },
    new() { Account = "Inventory vs cost layers", Ledger = await _journal.GetBalanceAsync(AccountCodes.Inventory), System = f.Inventory },
    new() { Account = "Delegate receivable vs delegates", Ledger = await _journal.GetBalanceAsync(AccountCodes.DelegateReceivable), System = f.DelegateReceivable },
    new() { Account = "Accounts payable vs supplier debt", Ledger = -await _journal.GetBalanceAsync(AccountCodes.AccountsPayable), System = f.AccountsPayable },
    new() { Account = "Customer wallets vs wallets", Ledger = -await _journal.GetBalanceAsync(AccountCodes.CustomerWallets), System = f.CustomerWallets },
    new() { Account = "Accrued trip fees vs unpaid fees", Ledger = -await _journal.GetBalanceAsync(AccountCodes.AccruedTripFees), System = f.AccruedTripFees },new() { Account = "Customer prepayments vs pending wallet orders", Ledger = -await _journal.GetBalanceAsync(AccountCodes.CustomerPrepayments), System = f.CustomerPrepayments }
};
        }

        // the same figures the rest of the system already shows
        private async Task<SystemFiguresDto> ComputeFiguresAsync()
        {
            var f = new SystemFiguresDto();

            var finance = await _financeRepository.GetQueryableAsync();
            var cashIn = await finance.Where(e => e.Direction == CashDirection.In).SumAsync(e => (long?)e.Amount) ?? 0;
            var cashOut = await finance.Where(e => e.Direction == CashDirection.Out).SumAsync(e => (long?)e.Amount) ?? 0;
            f.Cash = (int)(cashIn - cashOut);

            var layers = await _layerRepository.GetQueryableAsync();
            f.Inventory = (int)(await layers.SumAsync(l => (long?)((long)l.QuantityRemaining * l.UnitCost)) ?? 0);

            // cash on delivery through delegates: orders still out or delivered, minus what was handed over
            var orders = await _orderRepository.GetQueryableAsync();
            var due = await orders
                .Where(o => o.DeliveryAgentId != null && o.Payment == PaymentMethods.CashOnDelivery
                            && o.OrderStatus == Order.Status.Accepted
                            && (o.DeliveryStatus == DeliveryStatus.Assigned
                                || o.DeliveryStatus == DeliveryStatus.OutForDelivery
                                || o.DeliveryStatus == DeliveryStatus.Delivered))
                .SelectMany(o => o.OrderProducts!)
                .SumAsync(p => (long?)((long)p.price * p.quantity)) ?? 0;
            var handed = await (await _handoverRepository.GetQueryableAsync()).SumAsync(h => (long?)h.Amount) ?? 0;
            f.DelegateReceivable = (int)(due - handed);

            var bought = await (await _purchaseRepository.GetQueryableAsync()).SumAsync(p => (long?)p.Total) ?? 0;
            var paid = await (await _paymentRepository.GetQueryableAsync()).SumAsync(p => (long?)p.Amount) ?? 0;
            f.AccountsPayable = (int)(bought - paid);

            f.CustomerWallets = (int)(await (await _walletRepository.GetQueryableAsync()).SumAsync(w => (long?)w.Balance) ?? 0);

            f.AccruedTripFees = (int)(await orders
                .Where(o => o.TripFee > 0 && o.TripFeeSettlementId == null)
                .SumAsync(o => (long?)o.TripFee) ?? 0);
            f.CustomerPrepayments = (int)(await orders
    .Where(o => o.Payment == PaymentMethods.Wallet && o.OrderStatus == Order.Status.Pending)
    .SelectMany(o => o.OrderProducts!)
    .SumAsync(p => (long?)((long)p.price * p.quantity)) ?? 0);
            return f;
        }

        private static JournalLineDraft Side(string code, int amount, bool debitNormal)
        {
            var onDebit = debitNormal ? amount >= 0 : amount < 0;
            var abs = Math.Abs(amount);
            return onDebit ? JournalLineDraft.Dr(code, abs) : JournalLineDraft.Cr(code, abs);
        }
    }
}