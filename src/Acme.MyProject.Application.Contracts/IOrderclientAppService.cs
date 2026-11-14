using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Acme.MyProject
{
    public interface IOrderclientAppService:IApplicationService
    {
        Task<List<OrderDto>> GetListAsync();
        Task<OrderDto> GetAsync(int id);
    }
}
