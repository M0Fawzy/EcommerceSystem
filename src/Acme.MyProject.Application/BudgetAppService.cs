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
    public class BudgetAppService : ApplicationService, IBudgetAppService
    {
        private const int MaxAmount = 1_000_000_000;

        private readonly IRepository<Account, int> _accountRepository;
        private readonly IRepository<BudgetLine, int> _budgetRepository;
        private readonly IRepository<JournalLine, int> _lineRepository;

        public BudgetAppService(
            IRepository<Account, int> accountRepository,
            IRepository<BudgetLine, int> budgetRepository,
            IRepository<JournalLine, int> lineRepository)
        {
            _accountRepository = accountRepository;
            _budgetRepository = budgetRepository;
            _lineRepository = lineRepository;
        }

        public async Task<BudgetGridDto> GetBudgetAsync(int year)
        {
            CheckYear(year);
            var accounts = await BudgetAccountsAsync();
            var query = await _budgetRepository.GetQueryableAsync();
            var lines = await query.Where(b => b.Year == year).ToListAsync();
            return new BudgetGridDto
            {
                Year = year,
                Rows = accounts.Select(a => Row(a, m => lines.FirstOrDefault(b => b.AccountId == a.Id && b.Month == m)?.Amount ?? 0)).ToList()
            };
        }

        public async Task SaveBudgetAsync(SaveBudgetDto input)
        {
            CheckYear(input.Year);
            var accounts = await BudgetAccountsAsync();
            var rows = input.Rows ?? new List<SaveBudgetRowDto>();
            if (rows.Select(r => r.AccountId).Distinct().Count() != rows.Count)
            {
                throw new UserFriendlyException("An account appears more than once");
            }

            var query = await _budgetRepository.GetQueryableAsync();
            var existing = await query.Where(b => b.Year == input.Year).ToListAsync();
            var toInsert = new List<BudgetLine>();
            var toUpdate = new List<BudgetLine>();
            var toDelete = new List<BudgetLine>();

            foreach (var row in rows)
            {
                if (accounts.All(a => a.Id != row.AccountId))
                {
                    throw new UserFriendlyException("This account cannot be budgeted");
                }
                if (row.Months == null || row.Months.Length != 12)
                {
                    throw new UserFriendlyException("Every row needs 12 months");
                }
                for (var m = 1; m <= 12; m++)
                {
                    var amount = row.Months[m - 1];
                    if (amount < 0 || amount > MaxAmount)
                    {
                        throw new UserFriendlyException($"Amounts must be between 0 and {MaxAmount}");
                    }
                    var line = existing.FirstOrDefault(b => b.AccountId == row.AccountId && b.Month == m);
                    if (line == null)
                    {
                        if (amount > 0)
                        {
                            toInsert.Add(new BudgetLine { Year = input.Year, Month = m, AccountId = row.AccountId, Amount = amount });
                        }
                    }
                    else if (amount == 0)
                    {
                        toDelete.Add(line);                 // a zero plan is the same as no plan
                    }
                    else if (line.Amount != amount)
                    {
                        line.Amount = amount;
                        toUpdate.Add(line);
                    }
                }
            }

            if (toInsert.Any()) await _budgetRepository.InsertManyAsync(toInsert, autoSave: true);
            if (toUpdate.Any()) await _budgetRepository.UpdateManyAsync(toUpdate, autoSave: true);
            if (toDelete.Any()) await _budgetRepository.DeleteManyAsync(toDelete, autoSave: true);
        }

        // a starting point only: nothing is saved until the admin presses Save
        public async Task<BudgetGridDto> GetSuggestionAsync(int year, int percent)
        {
            CheckYear(year);
            if (percent < -90 || percent > 500)
            {
                throw new UserFriendlyException("The percentage must be between -90 and 500");
            }
            var accounts = await BudgetAccountsAsync();
            var actuals = await ActualsAsync(year - 1, accounts);
            return new BudgetGridDto
            {
                Year = year,
                Rows = accounts.Select(a => Row(a, m =>
                {
                    var last = actuals.TryGetValue((a.Id, m), out var v) ? v : 0;
                    return (int)Math.Max(0, Math.Round(last * (100 + percent) / 100.0));
                })).ToList()
            };
        }

        public async Task<BudgetCompareDto> GetComparisonAsync(int year, int fromMonth, int toMonth)
        {
            CheckYear(year);
            if (fromMonth < 1 || toMonth > 12 || fromMonth > toMonth)
            {
                throw new UserFriendlyException("Choose a valid range of months");
            }
            var accounts = await BudgetAccountsAsync();
            var plannedQuery = await _budgetRepository.GetQueryableAsync();
            var planned = await plannedQuery
                .Where(b => b.Year == year && b.Month >= fromMonth && b.Month <= toMonth).ToListAsync();
            var actuals = await ActualsAsync(year, accounts);

            var rows = new List<BudgetCompareRowDto>();
            foreach (var a in accounts)
            {
                var p = planned.Where(b => b.AccountId == a.Id).Sum(b => b.Amount);
                var act = Enumerable.Range(fromMonth, toMonth - fromMonth + 1)
                    .Sum(m => actuals.TryGetValue((a.Id, m), out var v) ? v : 0);
                if (p == 0 && act == 0)
                {
                    continue;
                }
                var variance = act - p;
                rows.Add(new BudgetCompareRowDto
                {
                    Code = a.Code,
                    Name = a.Name,
                    Type = a.Type,
                    Planned = p,
                    Actual = act,
                    Variance = variance,
                    VariancePercent = p != 0 ? Math.Round(variance * 100.0 / p, 1) : (double?)null,
                    // revenue above plan is good, an expense below plan is good
                    Favorable = IsRevenueSide(a) ? variance >= 0 : variance <= 0
                });
            }

            var months = new List<BudgetMonthDto>();
            for (var m = fromMonth; m <= toMonth; m++)
            {
                var plannedProfit = 0;
                var actualProfit = 0;
                foreach (var a in accounts)
                {
                    var sign = IsRevenueSide(a) ? 1 : -1;
                    plannedProfit += sign * planned.Where(b => b.AccountId == a.Id && b.Month == m).Sum(b => b.Amount);
                    actualProfit += sign * (actuals.TryGetValue((a.Id, m), out var v) ? v : 0);
                }
                months.Add(new BudgetMonthDto { Month = m, PlannedProfit = plannedProfit, ActualProfit = actualProfit });
            }

            return new BudgetCompareDto
            {
                Year = year,
                FromMonth = fromMonth,
                ToMonth = toMonth,
                PlannedProfit = months.Sum(m => m.PlannedProfit),
                ActualProfit = months.Sum(m => m.ActualProfit),
                Rows = rows,
                Months = months
            };
        }

        // ---------------- helpers ----------------

        private static bool IsBudgetable(Account a) => a.Type == AccountType.Revenue || a.Type == AccountType.Expense;

        // "Sales returns" is a revenue account that behaves like an expense: a deduction
        private static bool IsRevenueSide(Account a) => a.Type == AccountType.Revenue && a.Code != AccountCodes.SalesReturns;

        private async Task<List<Account>> BudgetAccountsAsync()
            => (await _accountRepository.GetListAsync()).Where(IsBudgetable).OrderBy(a => a.Code).ToList();

        private static BudgetRowDto Row(Account a, Func<int, int> amountForMonth) => new()
        {
            AccountId = a.Id,
            Code = a.Code,
            Name = a.Name,
            Type = a.Type,
            Months = Enumerable.Range(1, 12).Select(amountForMonth).ToArray()
        };

        // the actual amount per account and month, in the account's natural direction
        private async Task<Dictionary<(int AccountId, int Month), int>> ActualsAsync(int year, List<Account> accounts)
        {
            var start = new DateTime(year, 1, 1);
            var end = start.AddYears(1);
            var lines = await _lineRepository.GetQueryableAsync();
            var sums = await lines
                .Where(l => l.JournalEntry.Date >= start && l.JournalEntry.Date < end)
                .GroupBy(l => new { l.AccountId, Month = l.JournalEntry.Date.Month })
                .Select(g => new { g.Key.AccountId, g.Key.Month, Debit = g.Sum(l => (long)l.Debit), Credit = g.Sum(l => (long)l.Credit) })
                .ToListAsync();

            var result = new Dictionary<(int, int), int>();
            foreach (var s in sums)
            {
                var account = accounts.FirstOrDefault(a => a.Id == s.AccountId);
                if (account == null)
                {
                    continue;               // a balance sheet account
                }
                result[(s.AccountId, s.Month)] = (int)(IsRevenueSide(account) ? s.Credit - s.Debit : s.Debit - s.Credit);
            }
            return result;
        }

        private static void CheckYear(int year)
        {
            if (year < 2000 || year > 2100)
            {
                throw new UserFriendlyException("Choose a valid year");
            }
        }
    }
}