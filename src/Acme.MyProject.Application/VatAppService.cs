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
    public class VatAppService : ApplicationService, IVatAppService
    {
        private readonly IRepository<Order, int> _orderRepository;
        private readonly IRepository<ReturnRequest, int> _returnRepository;
        private readonly IRepository<Purchase, int> _purchaseRepository;
        private readonly IRepository<VatSettlement, int> _settlementRepository;
        private readonly FinanceRecorder _financeRecorder;
        private readonly JournalPoster _journalPoster;

        public VatAppService(
            IRepository<Order, int> orderRepository,
            IRepository<ReturnRequest, int> returnRepository,
            IRepository<Purchase, int> purchaseRepository,
            IRepository<VatSettlement, int> settlementRepository,
            FinanceRecorder financeRecorder,
            JournalPoster journalPoster)
        {
            _orderRepository = orderRepository;
            _returnRepository = returnRepository;
            _purchaseRepository = purchaseRepository;
            _settlementRepository = settlementRepository;
            _financeRecorder = financeRecorder;
            _journalPoster = journalPoster;
        }

        public async Task<VatPeriodDto> GetPreviewAsync(int year, int month)
        {
            var (start, end) = Range(year, month);
            return await BuildAsync(year, month, start, end);
        }

        public async Task<VatPeriodDto> SettleAsync(int year, int month)
        {
            var (start, end) = Range(year, month);
            if (end > DateTime.Now)
            {
                throw new UserFriendlyException("The month has not ended yet");
            }
            if (await _settlementRepository.AnyAsync(s => s.Year == year && s.Month == month))
            {
                throw new UserFriendlyException("This month was already settled");
            }
            var key = year * 12 + month;
            if (await _settlementRepository.AnyAsync(s => s.Year * 12 + s.Month > key))
            {
                throw new UserFriendlyException("A later month was already settled. Settle months in order");
            }

            var p = await BuildAsync(year, month, start, end);
            var settlement = await _settlementRepository.InsertAsync(new VatSettlement
            {
                Year = year,
                Month = month,
                OutputVat = p.OutputVat,
                InputVat = p.InputVat,
                CreditBroughtForward = p.CreditBroughtForward,
                NetPaid = p.NetToPay,
                CreditCarriedForward = p.CreditCarriedForward,
                Date = DateTime.Now,
                RecordedByUserId = CurrentUser.Id
            }, autoSave: true);

            await _financeRecorder.RecordOutAsync(FinanceCategory.VatPayment, p.NetToPay, $"VAT return {month}/{year}");
            await _journalPoster.PostVatSettlementAsync(settlement);
            p.Settled = true;
            return p;
        }

        public async Task<List<VatSettlementDto>> GetHistoryAsync()
        {
            var query = await _settlementRepository.GetQueryableAsync();
            return await query
                .OrderByDescending(s => s.Year).ThenByDescending(s => s.Month)
                .Take(24)
                .Select(s => new VatSettlementDto
                {
                    Date = s.Date,
                    Year = s.Year,
                    Month = s.Month,
                    OutputVat = s.OutputVat,
                    InputVat = s.InputVat,
                    CreditBroughtForward = s.CreditBroughtForward,
                    NetPaid = s.NetPaid,
                    CreditCarriedForward = s.CreditCarriedForward
                })
                .ToListAsync();
        }

        private async Task<VatPeriodDto> BuildAsync(int year, int month, DateTime start, DateTime end)
        {
            // VAT inside the prices of accepted, not-failed orders of the month, minus VAT inside accepted returns
            var orderQuery = await _orderRepository.GetQueryableAsync();
            var lines = await orderQuery
                .Where(o => o.OrderStatus == Order.Status.Accepted && o.DeliveryStatus != DeliveryStatus.Failed
                            && o.Date >= start && o.Date < end)
                .SelectMany(o => o.OrderProducts!, (o, p) => new { p.price, p.quantity })
                .ToListAsync();
            var output = lines.Sum(l => VatMath.VatIn(l.price * l.quantity));

            var returnQuery = await _returnRepository.GetQueryableAsync();
            var returnLines = await returnQuery
                .Where(r => r.Status == ReturnStatus.Accepted && r.Date >= start && r.Date < end)
                .SelectMany(r => r.Order.OrderProducts!, (r, p) => new { p.price, p.quantity })
                .ToListAsync();
            output -= returnLines.Sum(l => VatMath.VatIn(l.price * l.quantity));

            var purchaseQuery = await _purchaseRepository.GetQueryableAsync();
            var input = await purchaseQuery.Where(p => p.Date >= start && p.Date < end)
                .SumAsync(p => (int?)p.VatAmount) ?? 0;

            // an unused credit from the last settled month is brought forward
            var key = year * 12 + month;
            var previous = await (await _settlementRepository.GetQueryableAsync())
                .Where(s => s.Year * 12 + s.Month < key)
                .OrderByDescending(s => s.Year).ThenByDescending(s => s.Month)
                .FirstOrDefaultAsync();
            var credit = previous?.CreditCarriedForward ?? 0;

            var net = output - input - credit;
            return new VatPeriodDto
            {
                Year = year,
                Month = month,
                OutputVat = output,
                InputVat = input,
                CreditBroughtForward = credit,
                NetToPay = Math.Max(0, net),
                CreditCarriedForward = Math.Max(0, -net),
                Settled = await _settlementRepository.AnyAsync(s => s.Year == year && s.Month == month)
            };
        }

        private static (DateTime start, DateTime end) Range(int year, int month)
        {
            if (year < 2000 || year > 2100 || month < 1 || month > 12)
            {
                throw new UserFriendlyException("Choose a valid month");
            }
            var start = new DateTime(year, month, 1);
            return (start, start.AddMonths(1));
        }
    }
}