using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace Acme.MyProject
{
    public interface IWarehouseAppService : IApplicationService
    {
        Task<List<WarehouseDto>> GetListAsync();
        Task<List<WarehouseProductStockDto>> GetStockAsync(int id);
        Task CreateAsync(string name);
        Task DeleteAsync(int id);
    }
}
