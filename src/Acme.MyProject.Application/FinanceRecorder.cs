using Acme.MyProject.Entities;
using System;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Users;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject
{
    public class FinanceRecorder : ITransientDependency
    {
        private readonly IRepository<FinanceEntry, int> _repository;
        private readonly ICurrentUser _currentUser;

        public FinanceRecorder(IRepository<FinanceEntry, int> repository, ICurrentUser currentUser)
        {
            _repository = repository;
            _currentUser = currentUser;
        }

        public Task<FinanceEntry?> RecordInAsync(FinanceCategory category, int amount, string? description, int? sourceId = null)
    => AddAsync(CashDirection.In, category, amount, description, sourceId);

        public Task<FinanceEntry?> RecordOutAsync(FinanceCategory category, int amount, string? description, int? sourceId = null)
            => AddAsync(CashDirection.Out, category, amount, description, sourceId);

        private async Task<FinanceEntry?> AddAsync(CashDirection direction, FinanceCategory category, int amount,
            string? description, int? sourceId)
        {
            if (amount <= 0)
            {
                return null;
            }
            if (description != null && description.Length > FinanceConsts.MaxNoteLength)
            {
                description = description.Substring(0, FinanceConsts.MaxNoteLength);
            }
            return await _repository.InsertAsync(new FinanceEntry
            {
                Date = DateTime.Now,
                Direction = direction,
                Category = category,
                Amount = amount,
                Description = description,
                SourceId = sourceId,
                RecordedByUserId = _currentUser.Id
            }, autoSave: true);
        }
    }
}