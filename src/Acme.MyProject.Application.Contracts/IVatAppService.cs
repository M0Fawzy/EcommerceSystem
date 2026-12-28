using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace Acme.MyProject
{
    public interface IVatAppService : IApplicationService
    {
        Task<VatPeriodDto> GetPreviewAsync(int year, int month);
        Task<VatPeriodDto> SettleAsync(int year, int month);
        Task<List<VatSettlementDto>> GetHistoryAsync();
    }
}