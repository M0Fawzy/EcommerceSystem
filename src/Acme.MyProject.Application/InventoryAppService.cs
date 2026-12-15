using Acme.MyProject.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject
{
    [Authorize(Roles = "admin")]
    public class InventoryAppService : ApplicationService, IInventoryAppService
    {
        private readonly IRepository<Inventory, int> _inventoryRepository;
        private readonly IRepository<Warehouse, int> _warehouseRepository;
        private readonly IRepository<WarehouseStock> _warehouseStockRepository;
        private readonly StockMovementRecorder _stockMovementRecorder;
        private readonly CostLayerRecorder _costLayerRecorder;

        public InventoryAppService(
            IRepository<Inventory, int> inventoryRepository,
            IRepository<Warehouse, int> warehouseRepository,
            IRepository<WarehouseStock> warehouseStockRepository,
            StockMovementRecorder stockMovementRecorder,
            CostLayerRecorder costLayerRecorder)
        {
            _inventoryRepository = inventoryRepository;
            _warehouseRepository = warehouseRepository;
            _warehouseStockRepository = warehouseStockRepository;
            _stockMovementRecorder = stockMovementRecorder;
            _costLayerRecorder = costLayerRecorder;
        }

        public async Task<PagedResultDto<InventoryDto>> GetListAsync(GetInventoryListDto input)
        {
            IQueryable<Inventory> query = await _inventoryRepository.GetQueryableAsync();
            if (!string.IsNullOrWhiteSpace(input.SearchString))
            {
                query = query.Where(m => m.Product.Name.Contains(input.SearchString));
            }
            var totalCount = await query.CountAsync();

            var items = await query
                .OrderByDescending(m => m.Id)
                .Skip(input.SkipCount)
                .Take(input.MaxResultCount)
                .Select(m => new InventoryDto
                {
                    Id = m.Id,
                    ProductName = m.Product.Name ?? "",
                    Stock = m.Stock,
                    CurrentStock= m.CurrentStock,
                    ProductId = m.ProductId,
                })
                .ToListAsync();
            //var dtos = ObjectMapper.Map<List<Inventory>, List<InventoryDto>>(items);

            var productIds = items.Select(i => i.ProductId).ToList();
            var stockQuery = await _warehouseStockRepository.GetQueryableAsync();
            var rows = await stockQuery
                .Where(s => productIds.Contains(s.ProductId) && s.Quantity > 0)
                .OrderBy(s => s.WarehouseId)
                .Select(s => new { s.ProductId, s.WarehouseId, WarehouseName = s.Warehouse.Name, s.Quantity })
                .ToListAsync();

            foreach (var dto in items)
            {
                dto.Warehouses = rows
                    .Where(r => r.ProductId == dto.ProductId)
                    .Select(r => new WarehouseQuantityDto
                    {
                        WarehouseId = r.WarehouseId,
                        WarehouseName = r.WarehouseName,
                        Quantity = r.Quantity
                    })
                    .ToList();
            }
            return new PagedResultDto<InventoryDto>(totalCount, items);
        }
        public async Task<List<InventoryDto>> GetAllForRestockAsync()
        {
            var query = await _inventoryRepository.GetQueryableAsync();
            return await query
                .OrderBy(m => m.Product.Name)
                .Select(m => new InventoryDto
                {
                    Id = m.Id,
                    ProductId = m.ProductId,
                    ProductName = m.Product.Name ?? "",
                    Stock = m.Stock,
                    CurrentStock = m.CurrentStock
                })
                .ToListAsync();
        }
        public async Task RestockAsync(int productid, int warehouseId, int amount)
        {
            if (amount <= 0)
            {
                throw new UserFriendlyException("Amount must be greater than zero");
            }
            var queryable = await _inventoryRepository.GetQueryableAsync();
            var inventory = await queryable.FirstOrDefaultAsync(i => i.ProductId == productid);
            if (inventory == null)
            {
                throw new EntityNotFoundException(typeof(Inventory));
            }
            await _stockMovementRecorder.ApplyAsync(inventory, warehouseId, amount, StockMovementType.Receipt);
        }

        public async Task RestockManyAsync(int warehouseId, List<RestockItemDto> items)
        {
            if (items == null || items.Count == 0)
            {
                throw new UserFriendlyException("Enter an amount for at least one product");
            }
            if (items.Any(i => i.Amount <= 0))
            {
                throw new UserFriendlyException("Every amount must be greater than zero");
            }
            var ids = items.Select(i => i.ProductId).ToList();
            if (ids.Distinct().Count() != ids.Count)
            {
                throw new UserFriendlyException("A product appears more than once");
            }
            if (!await _warehouseRepository.AnyAsync(w => w.Id == warehouseId))
            {
                throw new EntityNotFoundException(typeof(Warehouse), warehouseId);
            }

            var queryable = await _inventoryRepository.GetQueryableAsync();
            var inventories = await queryable.Where(i => ids.Contains(i.ProductId)).ToListAsync();
            if (inventories.Count != ids.Count)
            {
                throw new EntityNotFoundException(typeof(Inventory));
            }

            foreach (var item in items)
            {
                var inventory = inventories.First(i => i.ProductId == item.ProductId);
                await _stockMovementRecorder.ApplyAsync(inventory, warehouseId, item.Amount, StockMovementType.Receipt);
            }
        }

        public async Task StocktakeAsync(int productid, int warehouseId, int counted)
        {
            if (counted < 0)
            {
                throw new UserFriendlyException("Counted quantity cannot be negative");
            }
            if (!await _warehouseRepository.AnyAsync(w => w.Id == warehouseId))
            {
                throw new EntityNotFoundException(typeof(Warehouse), warehouseId);
            }
            var queryable = await _inventoryRepository.GetQueryableAsync();
            var inventory = await queryable.FirstOrDefaultAsync(i => i.ProductId == productid);
            if (inventory == null)
            {
                throw new EntityNotFoundException(typeof(Inventory));
            }

            var stock = await _warehouseStockRepository.FindAsync(
                s => s.WarehouseId == warehouseId && s.ProductId == productid);
            var difference = counted - (stock?.Quantity ?? 0);
            if (difference == 0)
            {
                return;
            }
            if (difference < 0)
            {
                await _costLayerRecorder.EnsureAvailableAsync(productid, -difference);
            }
            await _stockMovementRecorder.ApplyAsync(inventory, warehouseId, difference, StockMovementType.Adjustment);
            if (difference < 0)
            {
                await _costLayerRecorder.ConsumeAsync(productid, -difference, null);       // written off at the oldest cost
            }
            else
            {
                var cost = await _costLayerRecorder.GetLatestUnitCostAsync(productid);
                await _costLayerRecorder.AddAsync(productid, difference, cost, CostLayerSource.Adjustment);
            }
        }

        public async Task TransferAsync(int productid, int fromWarehouseId, int toWarehouseId, int quantity)
        {
            await _stockMovementRecorder.TransferAsync(productid, fromWarehouseId, toWarehouseId, quantity);
        }
    }
}