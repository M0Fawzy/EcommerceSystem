using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Acme.MyProject
{
    public interface IDeliveryAgentAppService : IApplicationService
    {
        Task<List<DeliveryAgentDto>> GetListAsync();
        Task CreateAsync(CreateDeliveryAgentDto input);
        Task UpdateAsync(int id, UpdateDeliveryAgentDto input);
        Task RecordHandoverAsync(int id, int amount, string? note);
        Task<List<AgentHandoverDto>> GetHandoversAsync(int id);
    }

    public interface IDeliveryAppService : IApplicationService
    {
        Task<PagedResultDto<DeliveryDto>> GetMyListAsync(GetDeliveryListDto input);
        Task<int> GetMyBalanceAsync();
        Task StartAsync(int orderId);
        Task DeliveredAsync(int orderId);
        Task FailedAsync(int orderId, string reason);
    }
}