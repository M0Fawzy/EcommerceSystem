using Acme.MyProject.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;

namespace Acme.MyProject
{
    [Authorize(Roles = "admin")]
    public class StockMovementAppService : ApplicationService, IStockMovementAppService
    {
        private readonly IRepository<StockMovement, int> _stockMovementRepository;

        public StockMovementAppService(IRepository<StockMovement, int> stockMovementRepository)
        {
            _stockMovementRepository = stockMovementRepository;
        }

        public async Task<PagedResultDto<StockMovementDto>> GetListAsync(GetStockMovementListDto input)
        {
            IQueryable<StockMovement> query = await _stockMovementRepository.GetQueryableAsync();

            if (input.ProductId != null)
            {
                query = query.Where(m => m.ProductId == input.ProductId);
            }
            if (input.Type != null)
            {
                query = query.Where(m => m.Type == input.Type);
            }
            if (input.WarehouseId != null)
            {
                query = query.Where(m => m.WarehouseId == input.WarehouseId);
            }
            var totalCount = await query.CountAsync();

            var items = await query
                .OrderByDescending(m => m.Date)
                .ThenByDescending(m => m.Id)
                .Skip(input.SkipCount)
                .Take(input.MaxResultCount)
                .Select(m => new StockMovementDto
                {
                    Id = m.Id,
                    ProductName = m.Product.Name ?? "",
                    Type = m.Type,
                    UserName = m.User != null ? m.User.UserName : null,
                    Quantity = m.Quantity,
                    OrderId = m.OrderId,
                    Date = m.Date,
                    WarehouseName = m.Warehouse != null ? m.Warehouse.Name : null,
                    PurchaseId = m.PurchaseId
                })
                .ToListAsync();

            return new PagedResultDto<StockMovementDto>(totalCount, items);
        }
    }
}