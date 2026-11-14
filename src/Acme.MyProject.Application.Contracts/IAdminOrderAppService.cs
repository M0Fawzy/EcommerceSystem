using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace Acme.MyProject
{
    public interface IAdminOrderAppService:IApplicationService
    {
        Task<List<OrderDto>> GetListAsync();
        Task<OrderDto> GetAsync(int id);
        Task AcceptAsync(int id, int carrierId);
        Task RejectAsync(int id);

    }
}
