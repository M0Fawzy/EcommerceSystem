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
using Volo.Abp.Identity;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject
{
    [Authorize(Roles = "admin")]
    public class StatementAppService : ApplicationService, IStatementAppService
    {
        private readonly IRepository<Supplier, int> _supplierRepository;
        private readonly IRepository<Purchase, int> _purchaseRepository;
        private readonly IRepository<SupplierPayment, int> _paymentRepository;
        private readonly IRepository<DeliveryAgent, int> _agentRepository;
        private readonly IRepository<AgentHandover, int> _handoverRepository;
        private readonly IRepository<Carrier, int> _carrierRepository;
        private readonly IRepository<Order, int> _orderRepository;
        private readonly IRepository<TripFeeSettlement, int> _settlementRepository;
        private readonly IRepository<ReturnRequest, int> _returnRepository;
        private readonly IRepository<Wallet, int> _walletRepository;
        private readonly IRepository<WalletTransaction, int> _transactionRepository;
        private readonly IRepository<IdentityUser, Guid> _userRepository;

        public StatementAppService(
            IRepository<Supplier, int> supplierRepository,
            IRepository<Purchase, int> purchaseRepository,
            IRepository<SupplierPayment, int> paymentRepository,
            IRepository<DeliveryAgent, int> agentRepository,
            IRepository<AgentHandover, int> handoverRepository,
            IRepository<Carrier, int> carrierRepository,
            IRepository<Order, int> orderRepository,
            IRepository<TripFeeSettlement, int> settlementRepository,
            IRepository<ReturnRequest, int> returnRepository,
            IRepository<Wallet, int> walletRepository,
            IRepository<WalletTransaction, int> transactionRepository,
            IRepository<IdentityUser, Guid> userRepository)
        {
            _supplierRepository = supplierRepository;
            _purchaseRepository = purchaseRepository;
            _paymentRepository = paymentRepository;
            _agentRepository = agentRepository;
            _handoverRepository = handoverRepository;
            _carrierRepository = carrierRepository;
            _orderRepository = orderRepository;
            _settlementRepository = settlementRepository;
            _returnRepository = returnRepository;
            _walletRepository = walletRepository;
            _transactionRepository = transactionRepository;
            _userRepository = userRepository;
        }

        // ---------------- party lists ----------------

        public async Task<List<StatementPartyDto>> GetPartiesAsync(StatementPartyType type)
        {
            switch (type)
            {
                case StatementPartyType.Supplier:
                    {
                        var q = await _supplierRepository.GetQueryableAsync();
                        var rows = await q.OrderBy(s => s.User.UserName)
                            .Select(s => new { s.Id, Name = s.User.Name ?? s.User.UserName }).ToListAsync();
                        return rows.Select(r => new StatementPartyDto { Id = r.Id.ToString(), Name = r.Name }).ToList();
                    }
                case StatementPartyType.Delegate:
                    {
                        var q = await _agentRepository.GetQueryableAsync();
                        var rows = await q.OrderBy(a => a.User.UserName)
                            .Select(a => new { a.Id, Name = a.User.Name ?? a.User.UserName }).ToListAsync();
                        return rows.Select(r => new StatementPartyDto { Id = r.Id.ToString(), Name = r.Name }).ToList();
                    }
                case StatementPartyType.Carrier:
                    {
                        var q = await _carrierRepository.GetQueryableAsync();
                        var rows = await q.OrderBy(c => c.Name).Select(c => new { c.Id, c.Name }).ToListAsync();
                        return rows.Select(r => new StatementPartyDto { Id = r.Id.ToString(), Name = r.Name }).ToList();
                    }
                default:
                    {
                        var orders = await _orderRepository.GetQueryableAsync();
                        var ids = await orders.Select(o => o.UserId).Distinct().ToListAsync();
                        var users = await _userRepository.GetListAsync(u => ids.Contains(u.Id));
                        return users
                            .Select(u => new StatementPartyDto
                            {
                                Id = u.Id.ToString(),
                                Name = string.IsNullOrWhiteSpace(u.Name) ? u.UserName : u.Name
                            })
                            .OrderBy(p => p.Name).ToList();
                    }
            }
        }

        // ---------------- statements ----------------

        public async Task<StatementDto> GetStatementAsync(StatementPartyType type, string partyId, DateTime? from, DateTime? to)
        {
            switch (type)
            {
                case StatementPartyType.Supplier:
                    return Finish(await SupplierRowsAsync(ParseInt(partyId)), from, to, true);
                case StatementPartyType.Delegate:
                    return Finish(await DelegateRowsAsync(ParseInt(partyId)), from, to, true);
                case StatementPartyType.Carrier:
                    return Finish(await CarrierRowsAsync(ParseInt(partyId)), from, to, true);
                default:
                    if (!Guid.TryParse(partyId, out var userId))
                    {
                        throw new UserFriendlyException("Choose a client");
                    }
                    return Finish(await ClientRowsAsync(userId), from, to, false);
            }
        }

        // what we bought (one row per product line, so the statement shows quantity, unit price, VAT, total) and what we paid
        private async Task<List<StatementRowDto>> SupplierRowsAsync(int supplierId)
        {
            var rows = new List<StatementRowDto>();

            var purchaseQuery = await _purchaseRepository.GetQueryableAsync();
            var purchases = await purchaseQuery
                .Where(p => p.SupplierId == supplierId)
                .Include(p => p.Lines).ThenInclude(l => l.Product)
                .ToListAsync();
            foreach (var p in purchases)
            {
                foreach (var l in p.Lines ?? new List<PurchaseLine>())
                {
                    rows.Add(new StatementRowDto
                    {
                        Date = p.Date,
                        Sort = 0,
                        Type = "Purchase",
                        Reference = "#" + p.Id,
                        PurchaseId = p.Id,
                        Description = l.Product.Name,
                        Quantity = l.Quantity,
                        UnitPrice = l.UnitCost,
                        Vat = l.Vat,
                        Amount = -l.LineTotal
                    });
                }
            }

            var paymentQuery = await _paymentRepository.GetQueryableAsync();
            var payments = await paymentQuery.Where(p => p.SupplierId == supplierId).ToListAsync();
            foreach (var p in payments)
            {
                rows.Add(new StatementRowDto
                {
                    Date = p.Date,
                    Sort = 1,
                    Type = p.Type == SupplierPaymentType.DownPayment ? "Down payment" : "Debt payment",
                    Reference = p.PurchaseId != null ? "#" + p.PurchaseId : "",
                    PurchaseId = p.PurchaseId,
                    Description = p.Note,
                    Amount = p.Amount
                });
            }
            return rows;
        }

        // cash held by the delegate (+) and handed over (-), trip fees we owe him (-) and fees paid (+)
        private async Task<List<StatementRowDto>> DelegateRowsAsync(int agentId)
        {
            var rows = new List<StatementRowDto>();
            var orderQuery = await _orderRepository.GetQueryableAsync();

            var cash = await orderQuery.Where(o => o.DeliveryAgentId == agentId && o.CollectedAmount > 0)
                .Select(o => new { o.Id, Date = o.CompletedAt ?? o.Date, o.CollectedAmount }).ToListAsync();
            rows.AddRange(cash.Select(o => new StatementRowDto
            {
                Date = o.Date,
                Sort = 0,
                Type = "Cash collected",
                Reference = "#" + o.Id,
                Amount = o.CollectedAmount
            }));

            var handoverQuery = await _handoverRepository.GetQueryableAsync();
            var handovers = await handoverQuery.Where(h => h.DeliveryAgentId == agentId).ToListAsync();
            rows.AddRange(handovers.Select(h => new StatementRowDto
            {
                Date = h.Date,
                Sort = 1,
                Type = "Handover",
                Description = h.Note,
                Amount = -h.Amount
            }));

            var fees = await orderQuery.Where(o => o.DeliveryAgentId == agentId && o.TripFee > 0)
                .Select(o => new { o.Id, Date = o.TripFeeDate ?? o.Date, o.TripFee, o.DeliveryStatus }).ToListAsync();
            rows.AddRange(fees.Select(o => new StatementRowDto
            {
                Date = o.Date,
                Sort = 2,
                Type = "Trip fee earned",
                Reference = "#" + o.Id,
                Description = o.DeliveryStatus.ToString(),
                Amount = -o.TripFee
            }));

            var settlementQuery = await _settlementRepository.GetQueryableAsync();
            var settlements = await settlementQuery.Where(s => s.DeliveryAgentId == agentId).ToListAsync();
            rows.AddRange(settlements.Select(s => new StatementRowDto
            {
                Date = s.Date,
                Sort = 3,
                Type = "Fee payment",
                Description = $"{s.Month}/{s.Year}, {s.TripCount} trips",
                Amount = s.Amount
            }));
            return rows;
        }

        private async Task<List<StatementRowDto>> CarrierRowsAsync(int carrierId)
        {
            var rows = new List<StatementRowDto>();
            var orderQuery = await _orderRepository.GetQueryableAsync();

            var fees = await orderQuery.Where(o => o.CarrierId == carrierId && o.TripFee > 0)
                .Select(o => new { o.Id, Date = o.TripFeeDate ?? o.Date, o.TripFee }).ToListAsync();
            rows.AddRange(fees.Select(o => new StatementRowDto
            {
                Date = o.Date,
                Sort = 0,
                Type = "Trip fee earned",
                Reference = "#" + o.Id,
                Description = "Delivery",
                Amount = -o.TripFee
            }));

            var settlementQuery = await _settlementRepository.GetQueryableAsync();
            var settlements = await settlementQuery.Where(s => s.CarrierId == carrierId).ToListAsync();
            rows.AddRange(settlements.Select(s => new StatementRowDto
            {
                Date = s.Date,
                Sort = 1,
                Type = "Fee payment",
                Description = $"{s.Month}/{s.Year}, {s.TripCount} trips",
                Amount = s.Amount
            }));
            return rows;
        }

        // an activity list: orders, return requests and wallet movements (no balance)
        private async Task<List<StatementRowDto>> ClientRowsAsync(Guid userId)
        {
            var rows = new List<StatementRowDto>();
            var orderQuery = await _orderRepository.GetQueryableAsync();
            var orders = await orderQuery.Where(o => o.UserId == userId)
                .Select(o => new
                {
                    o.Id,
                    o.Date,
                    o.Payment,
                    o.OrderStatus,
                    Total = o.OrderProducts!.Sum(p => p.price * p.quantity)
                }).ToListAsync();
            rows.AddRange(orders.Select(o => new StatementRowDto
            {
                Date = o.Date,
                Sort = 0,
                Type = "Order",
                Reference = "#" + o.Id,
                Description = $"{o.Payment}, {o.OrderStatus}",
                Amount = o.Total
            }));

            var returnQuery = await _returnRepository.GetQueryableAsync();
            var returns = await returnQuery.Where(r => r.UserId == userId).ToListAsync();
            rows.AddRange(returns.Select(r => new StatementRowDto
            {
                Date = r.Date,
                Sort = 1,
                Type = "Return request",
                Reference = "#" + r.OrderId,
                Description = $"{r.Reason}, {r.Status}",
                Amount = 0
            }));

            var wallet = await _walletRepository.FindAsync(w => w.UserId == userId);
            if (wallet != null)
            {
                var transactionQuery = await _transactionRepository.GetQueryableAsync();
                var transactions = await transactionQuery.Where(t => t.WalletId == wallet.Id)
                    .Select(t => new { t.Date, t.Type, t.Amount, t.OrderId }).ToListAsync();
                rows.AddRange(transactions.Select(t => new StatementRowDto
                {
                    Date = t.Date,
                    Sort = 2,
                    Type = "Wallet: " + t.Type,
                    Reference = t.OrderId != null ? "#" + t.OrderId : "",
                    Amount = t.Amount
                }));
            }
            return rows;
        }

        // running balance over the whole history, then keep only the requested dates
        private static StatementDto Finish(List<StatementRowDto> all, DateTime? from, DateTime? to, bool showBalance)
        {
            all = all.OrderBy(r => r.Date).ThenBy(r => r.Sort).ToList();
            var running = 0;
            foreach (var r in all)
            {
                running += r.Amount;
                if (showBalance)
                {
                    r.Balance = running;
                }
            }

            var start = from?.Date;
            var end = to?.Date.AddDays(1);
            var rows = all.Where(r => (start == null || r.Date >= start) && (end == null || r.Date < end)).ToList();
            var opening = showBalance && start != null ? all.Where(r => r.Date < start).Sum(r => r.Amount) : 0;
            return new StatementDto
            {
                ShowBalance = showBalance,
                Opening = opening,
                Closing = rows.Count > 0 ? (rows.Last().Balance ?? 0) : opening,
                Rows = rows
            };
        }

        private static int ParseInt(string id)
        {
            if (!int.TryParse(id, out var value))
            {
                throw new UserFriendlyException("Choose from the list");
            }
            return value;
        }
    }
}