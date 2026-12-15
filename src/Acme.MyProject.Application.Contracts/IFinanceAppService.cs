using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Acme.MyProject
{
    public interface IFinanceAppService : IApplicationService
    {
        Task<CashSummaryDto> GetSummaryAsync(DateTime? from, DateTime? to);
        Task<PagedResultDto<FinanceEntryDto>> GetListAsync(GetFinanceEntryListDto input);
        Task AddManualAsync(CreateFinanceEntryDto input);
    }
}