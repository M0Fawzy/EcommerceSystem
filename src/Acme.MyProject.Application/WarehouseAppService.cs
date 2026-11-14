using Acme.MyProject.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;

namespace Acme.MyProject
{
    [Authorize(Roles = "admin")]
    public class WarehouseAppService : ApplicationService, IWarehouseAppService
    {
        private readonly IRepository<Warehouse, int> _warehouseRepository;
        private readonly IRepository<WarehouseStock> _warehouseStockRepository;
        private readonly IRepository<StockMovement, int> _stockMovementRepository;

        public WarehouseAppService(
            IRepository<Warehouse, int> warehouseRepository,
            IRepository<WarehouseStock> warehouseStockRepository,
            IRepository<StockMovement, int> stockMovementRepository)
        {
            _warehouseRepository = warehouseRepository;
            _warehouseStockRepository = warehouseStockRepository;
            _stockMovementRepository = stockMovementRepository;
        }

        public async Task<List<WarehouseDto>> GetListAsync()
        {
            var queryable = await _warehouseRepository.GetQueryableAsync();
            return await queryable
                .OrderBy(w => w.Id)
                .Select(w => new WarehouseDto
                {
                    Id = w.Id,
                    Name = w.Name,
                    TotalStock = w.Stocks.Sum(s => (int?)s.Quantity) ?? 0
                })
                .ToListAsync();
        }

        public async Task<List<WarehouseProductStockDto>> GetStockAsync(int id)
        {
            if (!await _warehouseRepository.AnyAsync(w => w.Id == id))
            {
                throw new EntityNotFoundException(typeof(Warehouse), id);
            }
            var queryable = await _warehouseStockRepository.GetQueryableAsync();
            return await queryable
                .Where(s => s.WarehouseId == id && s.Quantity > 0)
                .OrderBy(s => s.Product.Name)
                .Select(s => new WarehouseProductStockDto { ProductName = s.Product.Name ?? "", Quantity = s.Quantity })
                .ToListAsync();
        }

        public async Task CreateAsync(string name)
        {
            name = name?.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new UserFriendlyException("Name cannot be empty");
            }
            if (name.Length > WarehouseConsts.MaxNameLength)
            {
                throw new UserFriendlyException($"Name must be at most {WarehouseConsts.MaxNameLength} characters");
            }
            if (await _warehouseRepository.AnyAsync(w => w.Name == name))
            {
                throw new UserFriendlyException("A warehouse with this name already exists");
            }
            await _warehouseRepository.InsertAsync(new Warehouse { Name = name }, autoSave: true);
        }

        public async Task DeleteAsync(int id)
        {
            var warehouse = await _warehouseRepository.FindAsync(id);
            if (warehouse == null)
            {
                throw new EntityNotFoundException(typeof(Warehouse), id);
            }
            if (await _warehouseStockRepository.AnyAsync(s => s.WarehouseId == id && s.Quantity > 0))
            {
                throw new UserFriendlyException("This warehouse still holds stock. Transfer it out first.");
            }
            if (await _stockMovementRepository.AnyAsync(m => m.WarehouseId == id))
            {
                throw new UserFriendlyException("This warehouse has stock history and cannot be deleted.");
            }
            await _warehouseRepository.DeleteAsync(warehouse, autoSave: true);
        }
    }
}