using Acme.MyProject.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject
{
    [Authorize(Roles = "admin")]
    public class FinanceAppService : ApplicationService, IFinanceAppService
    {
        private readonly IRepository<FinanceEntry, int> _repository;
        private readonly FinanceRecorder _recorder;
        private readonly JournalPoster _journalPoster;

        public FinanceAppService(IRepository<FinanceEntry, int> repository, FinanceRecorder recorder, JournalPoster journalPoster)
        {
            _repository = repository;
            _recorder = recorder;
            _journalPoster = journalPoster;
        }

        public async Task<CashSummaryDto> GetSummaryAsync(DateTime? from, DateTime? to)
        {
            var all = await _repository.GetQueryableAsync();
            var range = InRange(all, from, to);

            var tci = await range.Where(e => e.Direction == CashDirection.In)
                .SumAsync(e => (int?)e.Amount) ?? 0;
            var tco = await range.Where(e => e.Direction == CashDirection.Out)
                .SumAsync(e => (int?)e.Amount) ?? 0;
            var opening = await OpeningBalanceAsync(all, from);

            return new CashSummaryDto
            {
                TotalIn = tci,
                TotalOut = tco,
                NetCashFlow = tci - tco,
                OpeningBalance = opening,
                ClosingBalance = opening + tci - tco
            };
        }

        public async Task<PagedResultDto<FinanceEntryDto>> GetListAsync(GetFinanceEntryListDto input)
        {
            var all = await _repository.GetQueryableAsync();
            var query = InRange(all, input.From, input.To);
            if (input.Direction != null)
            {
                query = query.Where(e => e.Direction == input.Direction);
            }

            var total = await query.CountAsync();
            var ordered = query.OrderBy(e => e.Date).ThenBy(e => e.Id);       // a checkbook reads oldest first
            var items = await ordered
                .Skip(input.SkipCount).Take(input.MaxResultCount)
                .Select(e => new FinanceEntryDto
                {
                    Id = e.Id,
                    Date = e.Date,
                    Direction = e.Direction,
                    Category = e.Category,
                    Amount = e.Amount,
                    Description = e.Description
                })
                .ToListAsync();

            if (input.Direction == null)
            {
                // running balance: opening + everything on earlier pages + this page so far
                var running = await OpeningBalanceAsync(all, input.From);
                if (input.SkipCount > 0)
                {
                    running += await ordered.Take(input.SkipCount)
                        .SumAsync(e => (int?)(e.Direction == CashDirection.In ? e.Amount : -e.Amount)) ?? 0;
                }
                foreach (var item in items)
                {
                    running += item.Direction == CashDirection.In ? item.Amount : -item.Amount;
                    item.BalanceAfter = running;
                }
            }
            return new PagedResultDto<FinanceEntryDto>(total, items);
        }

        public async Task AddManualAsync(CreateFinanceEntryDto input)
        {
            var description = input.Description?.Trim();
            if (input.Amount <= 0)
            {
                throw new UserFriendlyException("Amount must be greater than zero");
            }
            if (string.IsNullOrWhiteSpace(description))
            {
                throw new UserFriendlyException("Please write a description");
            }
            if (description.Length > FinanceConsts.MaxNoteLength)
            {
                throw new UserFriendlyException($"The description must be at most {FinanceConsts.MaxNoteLength} characters");
            }

            FinanceEntry? entry;
            if (input.IsRevenue)
            {
                entry = await _recorder.RecordInAsync(FinanceCategory.ManualRevenue, input.Amount, description);
            }
            else
            {
                entry = await _recorder.RecordOutAsync(FinanceCategory.ManualExpense, input.Amount, description);
            }
            if (entry != null)
            {
                await _journalPoster.PostManualAsync(entry);
            }
        }

        private static IQueryable<FinanceEntry> InRange(IQueryable<FinanceEntry> query, DateTime? from, DateTime? to)
        {
            if (from != null)
            {
                var start = from.Value.Date;
                query = query.Where(e => e.Date >= start);
            }
            if (to != null)
            {
                var end = to.Value.Date.AddDays(1);             // the end day is included
                query = query.Where(e => e.Date < end);
            }
            return query;
        }

        private static async Task<int> OpeningBalanceAsync(IQueryable<FinanceEntry> all, DateTime? from)
        {
            if (from == null)
            {
                return 0;
            }
            var start = from.Value.Date;
            return await all.Where(e => e.Date < start)
                .SumAsync(e => (int?)(e.Direction == CashDirection.In ? e.Amount : -e.Amount)) ?? 0;
        }
    }
}