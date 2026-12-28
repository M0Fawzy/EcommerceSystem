using Acme.MyProject.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Users;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject
{
    public record JournalLineDraft(string AccountCode, int Debit, int Credit,
        JournalPartyType PartyType = JournalPartyType.None, string? PartyKey = null)
    {
        public static JournalLineDraft Dr(string code, int amount, JournalPartyType party = JournalPartyType.None, string? key = null)
            => new(code, amount, 0, party, key);

        public static JournalLineDraft Cr(string code, int amount, JournalPartyType party = JournalPartyType.None, string? key = null)
            => new(code, 0, amount, party, key);
    }

    public class JournalRecorder : ITransientDependency
    {
        private readonly IRepository<Account, int> _accountRepository;
        private readonly IRepository<JournalEntry, int> _entryRepository;
        private readonly IRepository<JournalLine, int> _lineRepository;
        private readonly ICurrentUser _currentUser;
        private Dictionary<string, Account>? _accounts;

        public JournalRecorder(
            IRepository<Account, int> accountRepository,
            IRepository<JournalEntry, int> entryRepository,
            IRepository<JournalLine, int> lineRepository,
            ICurrentUser currentUser)
        {
            _accountRepository = accountRepository;
            _entryRepository = entryRepository;
            _lineRepository = lineRepository;
            _currentUser = currentUser;
        }

        // the hooks in Part 10 post nothing until the opening entry exists
        public Task<bool> IsStartedAsync() => _entryRepository.AnyAsync(e => e.Source == JournalSource.Opening);

        public async Task PostAsync(DateTime date, string description, JournalSource source, int? sourceId,
            IReadOnlyList<JournalLineDraft> lines, JournalKind kind = JournalKind.Normal)
        {
            var used = lines.Where(l => l.Debit != 0 || l.Credit != 0).ToList();      // zero lines are dropped
            if (used.Count == 0)
            {
                return;                                                                // nothing moved
            }
            if (used.Any(l => l.Debit < 0 || l.Credit < 0 || (l.Debit > 0 && l.Credit > 0)))
            {
                throw new InvalidOperationException($"Bad journal line in \"{description}\": one side only, never negative");
            }
            var debit = used.Sum(l => (long)l.Debit);
            var credit = used.Sum(l => (long)l.Credit);
            if (debit != credit)
            {
                // a programming error: it aborts the whole operation, so a business event can never save unbalanced books
                throw new InvalidOperationException($"Unbalanced journal entry \"{description}\": debits {debit}, credits {credit}");
            }
            if (sourceId != null && await _entryRepository.AnyAsync(e => e.Source == source && e.SourceId == sourceId && e.Kind == kind))
            {
                return;                                                                // this event was already booked
            }

            var accounts = await GetAccountsAsync();
            var entry = new JournalEntry
            {
                Date = date,
                Description = description.Length > FinanceConsts.MaxNoteLength
                    ? description.Substring(0, FinanceConsts.MaxNoteLength) : description,
                Source = source,
                SourceId = sourceId,
                Kind = kind,
                RecordedByUserId = _currentUser.Id,
                Lines = used.Select(l => new JournalLine
                {
                    AccountId = accounts[l.AccountCode].Id,
                    Debit = l.Debit,
                    Credit = l.Credit,
                    PartyType = l.PartyType,
                    PartyKey = l.PartyKey
                }).ToList()
            };
            await _entryRepository.InsertAsync(entry, autoSave: true);
        }

        // debit minus credit: positive = a debit balance (assets, expenses), negative = a credit balance
        public async Task<int> GetBalanceAsync(string accountCode)
        {
            var query = await _lineRepository.GetQueryableAsync();
            return await query.Where(l => l.Account.Code == accountCode)
                .SumAsync(l => (int?)(l.Debit - l.Credit)) ?? 0;
        }

        private async Task<Dictionary<string, Account>> GetAccountsAsync()
        {
            if (_accounts != null)
            {
                return _accounts;
            }
            var existing = await _accountRepository.GetListAsync();
            foreach (var d in AccountCodes.Defaults.Where(d => existing.All(a => a.Code != d.Code)))
            {
                existing.Add(await _accountRepository.InsertAsync(
                    new Account { Code = d.Code, Name = d.Name, Type = d.Type }, autoSave: true));
            }
            _accounts = existing.ToDictionary(a => a.Code);
            return _accounts;
        }
    }
}