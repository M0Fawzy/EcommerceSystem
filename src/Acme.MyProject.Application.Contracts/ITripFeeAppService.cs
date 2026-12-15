using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace Acme.MyProject
{
    public interface ITripFeeAppService : IApplicationService
    {
        Task<List<TripFeeLineDto>> GetUnsettledAsync(int year, int month);
        Task<TripFeeSettleResultDto> SettleAsync(int year, int month);
        Task<List<TripFeeSettlementDto>> GetHistoryAsync();
    }
}