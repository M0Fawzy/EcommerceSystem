using Acme.MyProject.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Users;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject
{
    public record IssueLine(Inventory Inventory, string ProductName, int Quantity);

    public class StockMovementRecorder : ITransientDependency
    {
        private readonly IRepository<Inventory, int> _inventoryRepository;
        private readonly IRepository<StockMovement, int> _stockMovementRepository;
        private readonly IRepository<Warehouse, int> _warehouseRepository;
        private readonly IRepository<WarehouseStock> _warehouseStockRepository;
        private readonly CostLayerRecorder _costLayerRecorder;
        private readonly ICurrentUser _currentUser;

        public StockMovementRecorder(
            IRepository<Inventory, int> inventoryRepository,
            IRepository<StockMovement, int> stockMovementRepository,
            IRepository<Warehouse, int> warehouseRepository,
            IRepository<WarehouseStock> warehouseStockRepository,
            CostLayerRecorder costLayerRecorder,
            ICurrentUser currentUser)
        {
            _inventoryRepository = inventoryRepository;
            _stockMovementRepository = stockMovementRepository;
            _warehouseRepository = warehouseRepository;
            _warehouseStockRepository = warehouseStockRepository;
            _costLayerRecorder = costLayerRecorder;
            _currentUser = currentUser;
        }

        public async Task<int> GetDefaultWarehouseIdAsync()
        {
            var queryable = await _warehouseRepository.GetQueryableAsync();
            var id = await queryable.OrderBy(w => w.Id).Select(w => (int?)w.Id).FirstOrDefaultAsync();
            if (id == null)
            {
                throw new UserFriendlyException("Create a warehouse first");
            }
            return id.Value;
        }

        // Changes one warehouse's stock and the product total, and writes the movement row.
        public async Task ApplyAsync(Inventory inventory, int warehouseId, int quantity, StockMovementType type, int? orderId = null, int? purchaseId = null)
        {
            if (!await _warehouseRepository.AnyAsync(w => w.Id == warehouseId))
            {
                throw new EntityNotFoundException(typeof(Warehouse), warehouseId);
            }

            var stock = await _warehouseStockRepository.FindAsync(
                s => s.WarehouseId == warehouseId && s.ProductId == inventory.ProductId);
            var current = stock?.Quantity ?? 0;
            if (current + quantity < 0)
            {
                throw new UserFriendlyException($"The warehouse has only {current} of this product");
            }

            if (stock == null)
            {
                await _warehouseStockRepository.InsertAsync(new WarehouseStock
                {
                    WarehouseId = warehouseId,
                    ProductId = inventory.ProductId,
                    Quantity = quantity
                }, autoSave: true);
            }
            else
            {
                stock.Quantity += quantity;
                await _warehouseStockRepository.UpdateAsync(stock, autoSave: true);
            }

            inventory.CurrentStock += quantity;
            if (type == StockMovementType.Receipt)
            {
                inventory.Stock += quantity;
            }
            await _inventoryRepository.UpdateAsync(inventory, autoSave: true);

            await RecordAsync(inventory.ProductId, quantity, type, warehouseId, orderId, purchaseId);
        }

        // For a new product: the inventory already holds the quantity, so only the warehouse row and history are added.
        public async Task RecordOpeningAsync(int productId, int warehouseId, int quantity)
        {
            await _warehouseStockRepository.InsertAsync(new WarehouseStock
            {
                WarehouseId = warehouseId,
                ProductId = productId,
                Quantity = quantity
            }, autoSave: true);
            await RecordAsync(productId, quantity, StockMovementType.Opening, warehouseId);
        }

        // Moves stock between warehouses. The product total does not change.
        public async Task TransferAsync(int productId, int fromWarehouseId, int toWarehouseId, int quantity)
        {
            if (quantity <= 0)
            {
                throw new UserFriendlyException("Quantity must be greater than zero");
            }
            if (fromWarehouseId == toWarehouseId)
            {
                throw new UserFriendlyException("Choose two different warehouses");
            }
            if (await _warehouseRepository.CountAsync(w => w.Id == fromWarehouseId || w.Id == toWarehouseId) != 2)
            {
                throw new EntityNotFoundException(typeof(Warehouse));
            }
            if (!await _inventoryRepository.AnyAsync(i => i.ProductId == productId))
            {
                throw new EntityNotFoundException(typeof(Inventory));
            }

            var source = await _warehouseStockRepository.FindAsync(
                s => s.WarehouseId == fromWarehouseId && s.ProductId == productId);
            if (source == null || source.Quantity < quantity)
            {
                throw new UserFriendlyException($"The source warehouse has only {source?.Quantity ?? 0} of this product");
            }
            var destination = await _warehouseStockRepository.FindAsync(
                s => s.WarehouseId == toWarehouseId && s.ProductId == productId);

            source.Quantity -= quantity;
            await _warehouseStockRepository.UpdateAsync(source, autoSave: true);

            if (destination == null)
            {
                await _warehouseStockRepository.InsertAsync(new WarehouseStock
                {
                    WarehouseId = toWarehouseId,
                    ProductId = productId,
                    Quantity = quantity
                }, autoSave: true);
            }
            else
            {
                destination.Quantity += quantity;
                await _warehouseStockRepository.UpdateAsync(destination, autoSave: true);
            }

            await RecordAsync(productId, -quantity, StockMovementType.Transfer, fromWarehouseId);
            await RecordAsync(productId, quantity, StockMovementType.Transfer, toWarehouseId);
        }

        // Issues an order's stock, taking from warehouses in Id order. One line per product.
        public async Task IssueAsync(List<IssueLine> lines, int orderId)
        {
            var productIds = lines.Select(l => l.Inventory.ProductId).ToList();
            var query = await _warehouseStockRepository.GetQueryableAsync();
            var stocks = await query
                .Where(s => productIds.Contains(s.ProductId) && s.Quantity > 0)
                .OrderBy(s => s.WarehouseId)
                .ToListAsync();

            // every product needs enough cost layers: checked before anything is written
            foreach (var line in lines)
            {
                await _costLayerRecorder.EnsureAvailableAsync(line.Inventory.ProductId, line.Quantity);
            }

            // work out the whole allocation first, and write nothing if any product is short
            var plan = new List<(WarehouseStock Stock, Inventory Inventory, int Take)>();
            foreach (var line in lines)
            {
                var remaining = line.Quantity;
                foreach (var stock in stocks.Where(s => s.ProductId == line.Inventory.ProductId))
                {
                    if (remaining == 0)
                    {
                        break;
                    }
                    var take = Math.Min(remaining, stock.Quantity);
                    plan.Add((stock, line.Inventory, take));
                    remaining -= take;
                }
                if (remaining > 0)
                {
                    throw new UserFriendlyException(
                        $"{line.ProductName} has only {line.Quantity - remaining} left across all warehouses. Reject this order or restock first.");
                }
            }

            foreach (var item in plan)
            {
                item.Stock.Quantity -= item.Take;
                await _warehouseStockRepository.UpdateAsync(item.Stock, autoSave: true);
                item.Inventory.CurrentStock -= item.Take;
                await RecordAsync(item.Stock.ProductId, -item.Take, StockMovementType.Issue, item.Stock.WarehouseId, orderId);
            }
            foreach (var inventory in plan.Select(p => p.Inventory).Distinct())
            {
                await _inventoryRepository.UpdateAsync(inventory, autoSave: true);
            }
            foreach (var line in lines)
            {
                await _costLayerRecorder.ConsumeAsync(line.Inventory.ProductId, line.Quantity, orderId);
            }
        }

        public async Task RecordAsync(int productId, int quantity, StockMovementType type, int warehouseId,
            int? orderId = null, int? purchaseId = null)
        {
            await _stockMovementRepository.InsertAsync(new StockMovement
            {
                ProductId = productId,
                WarehouseId = warehouseId,
                Type = type,
                Quantity = quantity,
                Date = DateTime.Now,
                UserId = _currentUser.Id,
                OrderId = orderId,
                PurchaseId = purchaseId
            }, autoSave: true);
        }
        // Puts back everything that was issued for an order, into the warehouses it came from.
        public async Task RestockOrderAsync(int orderId, StockMovementType type)
        {
            var movementQuery = await _stockMovementRepository.GetQueryableAsync();
            var issues = await movementQuery
                .Where(m => m.OrderId == orderId && m.Type == StockMovementType.Issue && m.WarehouseId != null)
                .ToListAsync();
            if (!issues.Any())
            {
                throw new UserFriendlyException("No stock movements were found for this order");
            }

            var productIds = issues.Select(m => m.ProductId).Distinct().ToList();
            var inventoryQuery = await _inventoryRepository.GetQueryableAsync();
            var inventories = await inventoryQuery.Where(i => productIds.Contains(i.ProductId)).ToListAsync();
            if (inventories.Count != productIds.Count)
            {
                throw new UserFriendlyException("An inventory record is missing");
            }

            foreach (var movement in issues)
            {
                var inventory = inventories.First(i => i.ProductId == movement.ProductId);
                await ApplyAsync(inventory, movement.WarehouseId!.Value, -movement.Quantity, type, orderId);
            }
            await _costLayerRecorder.RestoreOrderAsync(orderId);
        }
    }
}