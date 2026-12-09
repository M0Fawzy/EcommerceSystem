using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Acme.MyProject
{
    public interface IAdminOrderAppService:IApplicationService
    {
        Task<PagedResultDto<OrderDto>> GetListAsync(PagedAndSortedResultRequestDto input);
        Task<OrderDto> GetAsync(int id);
        Task AcceptAsync(int id, int? carrierId, int? deliveryAgentId);
        Task RejectAsync(int id);

    }
}
