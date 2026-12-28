using Acme.MyProject.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using Volo.Abp;
using Volo.Abp.Identity;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject
{
    [Authorize(Roles = "admin")]
    public class LedgerReportAppService : ApplicationService, ILedgerReportAppService
    {
        private const int MaxLedgerRows = 2000;

        private readonly IRepository<Account, int> _accountRepository;
        private readonly IRepository<JournalEntry, int> _entryRepository;
        private readonly IRepository<JournalLine, int> _lineRepository;
        private readonly IRepository<Supplier, int> _supplierRepository;
        private readonly IRepository<DeliveryAgent, int> _agentRepository;
        private readonly IRepository<Carrier, int> _carrierRepository;
        private readonly IRepository<IdentityUser, Guid> _userRepository;

        public LedgerReportAppService(
            IRepository<Account, int> accountRepository,
            IRepository<JournalEntry, int> entryRepository,
            IRepository<JournalLine, int> lineRepository,
            IRepository<Supplier, int> supplierRepository,
            IRepository<DeliveryAgent, int> agentRepository,
            IRepository<Carrier, int> carrierRepository,
            IRepository<IdentityUser, Guid> userRepository)
        {
            _accountRepository = accountRepository;
            _entryRepository = entryRepository;
            _lineRepository = lineRepository;
            _supplierRepository = supplierRepository;
            _agentRepository = agentRepository;
            _carrierRepository = carrierRepository;
            _userRepository = userRepository;
        }

        public async Task<ProfitLossDto> GetProfitLossAsync(DateTime from, DateTime to)
        {
            if (to.Date < from.Date)
            {
                throw new UserFriendlyException("The end date is before the start date");
            }
            var start = from.Date;
            var end = to.Date.AddDays(1);

            var lines = await _lineRepository.GetQueryableAsync();
            var sums = await lines
                .Where(l => l.JournalEntry.Date >= start && l.JournalEntry.Date < end)
                .GroupBy(l => l.Account.Code)
                .Select(g => new { Code = g.Key, Debit = g.Sum(l => (long)l.Debit), Credit = g.Sum(l => (long)l.Credit) })
                .ToListAsync();

            // revenue grows on the credit side, expenses (and the contra account "Sales returns") on the debit side
            int Revenue(string code) { var s = sums.FirstOrDefault(x => x.Code == code); return s == null ? 0 : (int)(s.Credit - s.Debit); }
            int Expense(string code) { var s = sums.FirstOrDefault(x => x.Code == code); return s == null ? 0 : (int)(s.Debit - s.Credit); }

            var sales = Revenue(AccountCodes.Sales);
            var returns = Expense(AccountCodes.SalesReturns);
            var netSales = sales - returns;
            var cogs = Expense(AccountCodes.CostOfGoodsSold);
            var gross = netSales - cogs;
            var otherRevenue = Revenue(AccountCodes.OtherRevenue);
            var tripFees = Expense(AccountCodes.TripFeeExpense);
            var otherExpenses = Expense(AccountCodes.OtherExpenses);
            var adjustments = Expense(AccountCodes.InventoryAdjustments);
            var net = gross + otherRevenue - tripFees - otherExpenses - adjustments;

            return new ProfitLossDto
            {
                Lines = new List<ProfitLossLineDto>
        {
            new() { Label = "Sales", Amount = sales },
            new() { Label = "Sales returns", Amount = returns, IsDeduction = true },
            new() { Label = "Net sales", Amount = netSales, IsTotal = true },
            new() { Label = "Cost of goods sold", Amount = cogs, IsDeduction = true },
            new() { Label = "Gross profit", Amount = gross, IsTotal = true },
            new() { Label = "Other revenue", Amount = otherRevenue },
            new() { Label = "Trip fees", Amount = tripFees, IsDeduction = true },
            new() { Label = "Other expenses", Amount = otherExpenses, IsDeduction = true },
            new() { Label = "Inventory adjustments", Amount = adjustments, IsDeduction = true },
            new() { Label = "Net profit", Amount = net, IsTotal = true }
        },
                NetSales = netSales,
                GrossProfit = gross,
                NetProfit = net,
                GrossMarginPercent = netSales != 0 ? Math.Round(gross * 100.0 / netSales, 1) : 0,
                NetMarginPercent = netSales != 0 ? Math.Round(net * 100.0 / netSales, 1) : 0
            };
        }
        public async Task<List<AccountDto>> GetAccountsAsync()
        {
            var accounts = await _accountRepository.GetListAsync();
            return accounts.OrderBy(a => a.Code)
                .Select(a => new AccountDto { Id = a.Id, Code = a.Code, Name = a.Name, Type = a.Type }).ToList();
        }

        public async Task<PagedResultDto<JournalEntryDto>> GetJournalAsync(
            DateTime? from, DateTime? to, JournalSource? source, PagedAndSortedResultRequestDto input)
        {
            IQueryable<JournalEntry> query = await _entryRepository.GetQueryableAsync();
            if (from != null)
            {
                var start = from.Value.Date;
                query = query.Where(e => e.Date >= start);
            }
            if (to != null)
            {
                var end = to.Value.Date.AddDays(1);
                query = query.Where(e => e.Date < end);
            }
            if (source != null)
            {
                query = query.Where(e => e.Source == source);
            }

            var total = await query.CountAsync();
            var entries = await query
                .OrderByDescending(e => e.Date).ThenByDescending(e => e.Id)
                .Skip(input.SkipCount).Take(input.MaxResultCount)
                .Include(e => e.Lines).ThenInclude(l => l.Account)
                .ToListAsync();

            var names = await ResolvePartyNamesAsync(entries.SelectMany(e => e.Lines).Select(l => (l.PartyType, l.PartyKey)));
            var items = entries.Select(e => new JournalEntryDto
            {
                Id = e.Id,
                Date = e.Date,
                Description = e.Description,
                Source = e.Source,
                SourceId = e.SourceId,
                Lines = e.Lines.OrderByDescending(l => l.Debit).ThenBy(l => l.Id).Select(l => new JournalLineViewDto
                {
                    AccountCode = l.Account.Code,
                    AccountName = l.Account.Name,
                    Debit = l.Debit,
                    Credit = l.Credit,
                    PartyType = l.PartyType,
                    PartyKey = l.PartyKey,
                    PartyName = PartyLabel(names, l.PartyType, l.PartyKey)
                }).ToList()
            }).ToList();
            return new PagedResultDto<JournalEntryDto>(total, items);
        }

        public async Task<LedgerDto> GetLedgerAsync(int accountId, DateTime? from, DateTime? to,
            JournalPartyType? partyType, string? partyKey)
        {
            var account = await _accountRepository.GetAsync(accountId);
            // assets and expenses grow on the debit side; so does the contra-revenue account "Sales returns"
            var debitNormal = account.Type == AccountType.Asset || account.Type == AccountType.Expense
                              || account.Code == AccountCodes.SalesReturns;
            var sign = debitNormal ? 1 : -1;

            IQueryable<JournalLine> lines = (await _lineRepository.GetQueryableAsync()).Where(l => l.AccountId == accountId);
            if (partyType != null && partyType != JournalPartyType.None)
            {
                lines = lines.Where(l => l.PartyType == partyType);
                if (!string.IsNullOrWhiteSpace(partyKey))
                {
                    var key = partyKey.Trim();
                    lines = lines.Where(l => l.PartyKey == key);
                }
            }

            var opening = 0;
            var range = lines;
            if (from != null)
            {
                var start = from.Value.Date;
                var before = lines.Where(l => l.JournalEntry.Date < start);
                if (account.Type == AccountType.Revenue || account.Type == AccountType.Expense)
                {
                    var yearStart = new DateTime(start.Year, 1, 1);
                    before = before.Where(l => l.JournalEntry.Date >= yearStart);     // income accounts restart each year
                }
                opening = sign * (await before.SumAsync(l => (int?)(l.Debit - l.Credit)) ?? 0);
                range = range.Where(l => l.JournalEntry.Date >= start);
            }
            if (to != null)
            {
                var end = to.Value.Date.AddDays(1);
                range = range.Where(l => l.JournalEntry.Date < end);
            }

            var rows = await range
                .OrderBy(l => l.JournalEntry.Date).ThenBy(l => l.Id)
                .Take(MaxLedgerRows + 1)
                .Select(l => new LedgerRowDto
                {
                    Date = l.JournalEntry.Date,
                    EntryId = l.JournalEntryId,
                    Description = l.JournalEntry.Description,
                    Source = l.JournalEntry.Source,
                    Debit = l.Debit,
                    Credit = l.Credit,
                    PartyType = l.PartyType,
                    PartyKey = l.PartyKey
                })
                .ToListAsync();

            var truncated = rows.Count > MaxLedgerRows;
            if (truncated)
            {
                rows.RemoveAt(rows.Count - 1);
            }

            var names = await ResolvePartyNamesAsync(rows.Select(r => (r.PartyType, r.PartyKey)));
            foreach (var r in rows)
            {
                r.PartyName = PartyLabel(names, r.PartyType, r.PartyKey);
            }

            var running = opening;
            foreach (var r in rows)
            {
                running += sign * (r.Debit - r.Credit);
                r.Balance = running;
            }
            return new LedgerDto
            {
                AccountName = account.Name,
                DebitNormal = debitNormal,
                Opening = opening,
                Closing = running,
                Truncated = truncated,
                Rows = rows
            };
        }

        public async Task<TrialBalanceDto> GetTrialBalanceAsync(DateTime? asOf)
        {
            var accounts = await _accountRepository.GetListAsync();
            var cutoff = (asOf ?? DateTime.Now).Date;
            var end = cutoff.AddDays(1);
            var yearStart = new DateTime(cutoff.Year, 1, 1);

            IQueryable<JournalLine> lines = (await _lineRepository.GetQueryableAsync())
                .Where(l => l.JournalEntry.Date < end);

            // for every account: everything up to the date, and the part that happened before this year
            var sums = await lines.GroupBy(l => l.AccountId)
                .Select(g => new
                {
                    Id = g.Key,
                    Debit = g.Sum(l => (long)l.Debit),
                    Credit = g.Sum(l => (long)l.Credit),
                    PriorDebit = g.Sum(l => l.JournalEntry.Date < yearStart ? (long)l.Debit : 0L),
                    PriorCredit = g.Sum(l => l.JournalEntry.Date < yearStart ? (long)l.Credit : 0L)
                })
                .ToListAsync();

            long priorProfit = 0;
            var rows = new List<TrialBalanceRowDto>();
            foreach (var a in accounts.OrderBy(a => a.Code))
            {
                var s = sums.FirstOrDefault(x => x.Id == a.Id);
                long debit = s?.Debit ?? 0;
                long credit = s?.Credit ?? 0;

                if (a.Type == AccountType.Revenue || a.Type == AccountType.Expense)
                {
                    // income accounts restart every year: earlier years move into retained earnings
                    priorProfit += (s?.PriorCredit ?? 0) - (s?.PriorDebit ?? 0);
                    debit -= s?.PriorDebit ?? 0;
                    credit -= s?.PriorCredit ?? 0;
                }

                var net = debit - credit;           // each account shows on the side of its balance
                if (net != 0)
                {
                    rows.Add(new TrialBalanceRowDto
                    {
                        Code = a.Code,
                        Name = a.Name,
                        Type = a.Type,
                        Debit = net > 0 ? net : 0,
                        Credit = net < 0 ? -net : 0
                    });
                }
            }

            if (priorProfit != 0)
            {
                rows.Add(new TrialBalanceRowDto
                {
                    Code = "",
                    Name = "Retained earnings (previous years)",
                    Type = AccountType.Equity,
                    Debit = priorProfit < 0 ? -priorProfit : 0,
                    Credit = priorProfit > 0 ? priorProfit : 0
                });
            }

            return new TrialBalanceDto
            {
                Rows = rows,
                TotalDebit = rows.Sum(r => r.Debit),
                TotalCredit = rows.Sum(r => r.Credit)
            };
        }
        // one query per party type, for all the lines on the page at once
        private async Task<Dictionary<(JournalPartyType, string), string>> ResolvePartyNamesAsync(
            IEnumerable<(JournalPartyType Type, string? Key)> parties)
        {
            var result = new Dictionary<(JournalPartyType, string), string>();
            var wanted = parties.Where(p => p.Type != JournalPartyType.None && !string.IsNullOrEmpty(p.Key)).Distinct().ToList();

            List<int> IntIds(JournalPartyType type) => wanted.Where(p => p.Type == type)
                .Select(p => int.TryParse(p.Key, out var i) ? i : -1).Where(i => i > 0).ToList();

            var supplierIds = IntIds(JournalPartyType.Supplier);
            if (supplierIds.Any())
            {
                var q = await _supplierRepository.GetQueryableAsync();
                foreach (var s in await q.Where(s => supplierIds.Contains(s.Id)).Select(s => new { s.Id, s.Name }).ToListAsync())
                {
                    result[(JournalPartyType.Supplier, s.Id.ToString())] = s.Name;
                }
            }

            var agentIds = IntIds(JournalPartyType.Delegate);
            if (agentIds.Any())
            {
                var q = await _agentRepository.GetQueryableAsync();
                foreach (var a in await q.Where(a => agentIds.Contains(a.Id))
                             .Select(a => new { a.Id, a.User.Name, a.User.UserName }).ToListAsync())
                {
                    result[(JournalPartyType.Delegate, a.Id.ToString())] = string.IsNullOrWhiteSpace(a.Name) ? a.UserName : a.Name;
                }
            }

            var carrierIds = IntIds(JournalPartyType.Carrier);
            if (carrierIds.Any())
            {
                var q = await _carrierRepository.GetQueryableAsync();
                foreach (var c in await q.Where(c => carrierIds.Contains(c.Id)).Select(c => new { c.Id, c.Name }).ToListAsync())
                {
                    result[(JournalPartyType.Carrier, c.Id.ToString())] = c.Name;
                }
            }

            var clientIds = wanted.Where(p => p.Type == JournalPartyType.Client)
                .Select(p => Guid.TryParse(p.Key, out var g) ? g : Guid.Empty).Where(g => g != Guid.Empty).ToList();
            if (clientIds.Any())
            {
                foreach (var u in await _userRepository.GetListAsync(u => clientIds.Contains(u.Id)))
                {
                    result[(JournalPartyType.Client, u.Id.ToString())] = string.IsNullOrWhiteSpace(u.Name) ? u.UserName : u.Name;
                }
            }
            return result;
        }

        private static string PartyLabel(Dictionary<(JournalPartyType, string), string> names, JournalPartyType type, string? key)
        {
            if (type == JournalPartyType.None || string.IsNullOrEmpty(key))
            {
                return "";
            }
            return names.TryGetValue((type, key), out var name) && !string.IsNullOrWhiteSpace(name) ? name : type + " #" + key;
        }
    }
}