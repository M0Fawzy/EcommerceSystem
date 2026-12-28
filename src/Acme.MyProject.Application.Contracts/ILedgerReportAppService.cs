using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject
{
    public interface ILedgerReportAppService : IApplicationService
    {
        Task<List<AccountDto>> GetAccountsAsync();
        Task<PagedResultDto<JournalEntryDto>> GetJournalAsync(DateTime? from, DateTime? to, JournalSource? source, PagedAndSortedResultRequestDto input);
        Task<LedgerDto> GetLedgerAsync(int accountId, DateTime? from, DateTime? to, JournalPartyType? partyType, string? partyKey);
        Task<TrialBalanceDto> GetTrialBalanceAsync(DateTime? asOf);
        Task<ProfitLossDto> GetProfitLossAsync(DateTime from, DateTime to);
    }
}