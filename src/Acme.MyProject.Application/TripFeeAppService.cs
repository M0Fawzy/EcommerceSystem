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
    public class TripFeeAppService : ApplicationService, ITripFeeAppService
    {
        private readonly IRepository<Order, int> _orderRepository;
        private readonly IRepository<TripFeeSettlement, int> _settlementRepository;
        private readonly IRepository<DeliveryAgent, int> _agentRepository;
        private readonly IRepository<Carrier, int> _carrierRepository;
        private readonly FinanceRecorder _financeRecorder;
        private readonly JournalPoster _journalPoster;

        public TripFeeAppService(
            IRepository<Order, int> orderRepository,
            IRepository<TripFeeSettlement, int> settlementRepository,
            IRepository<DeliveryAgent, int> agentRepository,
            IRepository<Carrier, int> carrierRepository,
            FinanceRecorder financeRecorder,
            JournalPoster journalPoster)
        {
            _orderRepository = orderRepository;
            _settlementRepository = settlementRepository;
            _agentRepository = agentRepository;
            _carrierRepository = carrierRepository;
            _financeRecorder = financeRecorder;
            _journalPoster = journalPoster;
        }

        // everything earned before the end of that month and not paid yet
        public async Task<List<TripFeeLineDto>> GetUnsettledAsync(int year, int month)
        {
            var end = MonthEnd(year, month);
            var query = await _orderRepository.GetQueryableAsync();
            var rows = await query
                .Where(o => o.TripFee > 0 && o.TripFeeSettlementId == null && o.TripFeeDate < end)
                .Select(o => new { o.DeliveryAgentId, o.CarrierId, o.TripFee })
                .ToListAsync();

            var groups = rows
                .GroupBy(o => new { IsAgent = o.DeliveryAgentId != null, Id = o.DeliveryAgentId ?? o.CarrierId ?? 0 })
                .ToList();

            var agentIds = groups.Where(g => g.Key.IsAgent).Select(g => g.Key.Id).ToList();
            var agentQuery = await _agentRepository.GetQueryableAsync();
            var agentNames = await agentQuery.Where(a => agentIds.Contains(a.Id))
                .Select(a => new { a.Id, Name = a.User.Name ?? a.User.UserName }).ToListAsync();

            var carrierIds = groups.Where(g => !g.Key.IsAgent).Select(g => g.Key.Id).ToList();
            var carrierQuery = await _carrierRepository.GetQueryableAsync();
            var carrierNames = await carrierQuery.Where(c => carrierIds.Contains(c.Id))
                .Select(c => new { c.Id, c.Name }).ToListAsync();

            return groups.Select(g => new TripFeeLineDto
            {
                PartyType = g.Key.IsAgent ? TripPartyType.Delegate : TripPartyType.Carrier,
                PartyId = g.Key.Id,
                Name = (g.Key.IsAgent
                    ? agentNames.FirstOrDefault(a => a.Id == g.Key.Id)?.Name
                    : carrierNames.FirstOrDefault(c => c.Id == g.Key.Id)?.Name) ?? "",
                Trips = g.Count(),
                Amount = g.Sum(x => x.TripFee)
            }).OrderBy(x => x.PartyType).ThenBy(x => x.Name).ToList();
        }

        public async Task<TripFeeSettleResultDto> SettleAsync(int year, int month)
        {
            var end = MonthEnd(year, month);
            var now = DateTime.Now;
            if (new DateTime(year, month, 1) > new DateTime(now.Year, now.Month, 1))
            {
                throw new UserFriendlyException("You cannot settle a month that has not started");
            }

            var query = await _orderRepository.GetQueryableAsync();
            var orders = await query
                .Where(o => o.TripFee > 0 && o.TripFeeSettlementId == null && o.TripFeeDate < end)
                .ToListAsync();

            var result = new TripFeeSettleResultDto();
            var groups = orders.GroupBy(o => new { IsAgent = o.DeliveryAgentId != null, Id = o.DeliveryAgentId ?? o.CarrierId ?? 0 });
            foreach (var g in groups)
            {
                var amount = g.Sum(o => o.TripFee);
                var settlement = await _settlementRepository.InsertAsync(new TripFeeSettlement
                {
                    PartyType = g.Key.IsAgent ? TripPartyType.Delegate : TripPartyType.Carrier,
                    DeliveryAgentId = g.Key.IsAgent ? g.Key.Id : (int?)null,
                    CarrierId = g.Key.IsAgent ? (int?)null : g.Key.Id,
                    Year = year,
                    Month = month,
                    TripCount = g.Count(),
                    Amount = amount,
                    Date = now,
                    RecordedByUserId = CurrentUser.Id
                }, autoSave: true);

                foreach (var o in g)
                {
                    o.TripFeeSettlementId = settlement.Id;      // paid: can never be settled again
                }
                await _orderRepository.UpdateManyAsync(g.ToList(), autoSave: true);

                await _financeRecorder.RecordOutAsync(FinanceCategory.TripFee, amount,
                    $"Trip fees {month}/{year}, {g.Count()} trips, {(g.Key.IsAgent ? "delegate" : "carrier")} #{g.Key.Id}",
                    settlement.Id);
                await _journalPoster.PostTripFeeSettledAsync(settlement);
                result.Parties++;
                result.Trips += g.Count();
                result.Amount += amount;
            }
            return result;
        }

        public async Task<List<TripFeeSettlementDto>> GetHistoryAsync()
        {
            var query = await _settlementRepository.GetQueryableAsync();
            return await query
                .OrderByDescending(s => s.Date).ThenByDescending(s => s.Id)
                .Take(50)
                .Select(s => new TripFeeSettlementDto
                {
                    Date = s.Date,
                    PartyType = s.PartyType,
                    Name = s.DeliveryAgent != null
                        ? (s.DeliveryAgent.User.Name ?? s.DeliveryAgent.User.UserName)
                        : s.Carrier!.Name,
                    Year = s.Year,
                    Month = s.Month,
                    TripCount = s.TripCount,
                    Amount = s.Amount
                })
                .ToListAsync();
        }

        private static DateTime MonthEnd(int year, int month)
        {
            if (year < 2000 || year > 2100 || month < 1 || month > 12)
            {
                throw new UserFriendlyException("Choose a valid month");
            }
            return new DateTime(year, month, 1).AddMonths(1);
        }
    }
}