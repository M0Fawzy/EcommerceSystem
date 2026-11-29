using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Acme.MyProject
{
    public interface IInventoryAppService:IApplicationService
    {
        Task<PagedResultDto<InventoryDto>> GetListAsync(GetInventoryListDto input);
        Task<List<InventoryDto>> GetAllForRestockAsync();
        Task RestockAsync(int productid, int warehouseId, int amount);
        Task RestockManyAsync(int warehouseId, List<RestockItemDto> items);
        Task StocktakeAsync(int productid, int warehouseId, int counted);
        Task TransferAsync(int productid, int fromWarehouseId, int toWarehouseId, int quantity);
    }
}
