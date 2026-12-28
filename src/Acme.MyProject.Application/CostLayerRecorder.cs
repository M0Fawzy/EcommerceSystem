using Acme.MyProject.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject
{
    public class CostLayerRecorder : ITransientDependency
    {
        private readonly IRepository<CostLayer, int> _layerRepository;
        private readonly IRepository<CostConsumption, int> _consumptionRepository;
        private readonly IRepository<Product, int> _productRepository;
        private readonly JournalPoster _journalPoster;

        public CostLayerRecorder(
            IRepository<CostLayer, int> layerRepository,
            IRepository<CostConsumption, int> consumptionRepository,
            IRepository<Product, int> productRepository,
            JournalPoster journalPoster)
        {
            _layerRepository = layerRepository;
            _consumptionRepository = consumptionRepository;
            _productRepository = productRepository;
            _journalPoster = journalPoster;
        }

        // the guess used for stock that has no recorded cost: the price minus the markup
        public static int OpeningCostFor(int price) => VatMath.CostFromPrice(price);


        public async Task AddAsync(int productId, int quantity, int unitCost, CostLayerSource source, int? purchaseLineId = null)
        {
            if (quantity <= 0)
            {
                return;
            }
            var layer= await _layerRepository.InsertAsync(new CostLayer
            {
                ProductId = productId,
                PurchaseLineId = purchaseLineId,
                Source = source,
                // opening stock is older than anything bought through a purchase, so it is consumed first
                ReceivedAt = source == CostLayerSource.Opening ? new DateTime(2000, 1, 1) : DateTime.Now,
                QuantityReceived = quantity,
                QuantityRemaining = quantity,
                UnitCost = unitCost
            }, autoSave: true);
            var value = quantity * unitCost;
            if (source == CostLayerSource.Opening)
            {
                await _journalPoster.PostOpeningStockAsync(layer.Id, value);
            }
            else if (source == CostLayerSource.Adjustment)
            {
                await _journalPoster.PostStockGainAsync(value);
            }
            await RefreshPriceAsync(productId);
        }

        // Call this BEFORE writing anything, so a shortage is rejected with nothing saved.
        public async Task EnsureAvailableAsync(int productId, int quantity)
        {
            var query = await _layerRepository.GetQueryableAsync();
            var available = await query.Where(l => l.ProductId == productId)
                .SumAsync(l => (int?)l.QuantityRemaining) ?? 0;
            if (available < quantity)
            {
                var name = (await _productRepository.FindAsync(productId))?.Name;
                throw new UserFriendlyException(
                    $"{name} has only {available} units with a recorded cost, but {quantity} are needed. Run \"Create opening costs\" in Inventory first");
            }
        }

        // Takes units from the oldest layers first. Returns the total cost taken.
        public async Task<int> ConsumeAsync(int productId, int quantity, int? orderId)
        {
            var query = await _layerRepository.GetQueryableAsync();
            var layers = await query
                .Where(l => l.ProductId == productId && l.QuantityRemaining > 0)
                .OrderBy(l => l.ReceivedAt).ThenBy(l => l.Id)
                .ToListAsync();

            var remaining = quantity;
            long cost = 0;
            foreach (var layer in layers)
            {
                if (remaining == 0)
                {
                    break;
                }
                var take = Math.Min(remaining, layer.QuantityRemaining);
                layer.QuantityRemaining -= take;
                await _layerRepository.UpdateAsync(layer, autoSave: true);
                await _consumptionRepository.InsertAsync(new CostConsumption
                {
                    CostLayerId = layer.Id,
                    ProductId = productId,
                    OrderId = orderId,
                    Quantity = take,
                    UnitCost = layer.UnitCost,
                    Date = DateTime.Now
                }, autoSave: true);
                remaining -= take;
                cost += (long)take * layer.UnitCost;
            }
            if (remaining > 0)
            {
                throw new InvalidOperationException("Cost layers ran out: call EnsureAvailableAsync first");
            }
            if (orderId == null && cost > 0)
            {
                await _journalPoster.PostStockLossAsync((int)cost);        // a stocktake write-off
            }
            await RefreshPriceAsync(productId);
            return (int)cost;
        }

        // Puts an order's units back into the layers they came from. Safe to call twice.
        public async Task RestoreOrderAsync(int orderId)
        {
            var query = await _consumptionRepository.GetQueryableAsync();
            var consumptions = await query
                .Where(c => c.OrderId == orderId && !c.Reversed)
                .Include(c => c.CostLayer)
                .ToListAsync();
            foreach (var c in consumptions)
            {
                c.CostLayer.QuantityRemaining += c.Quantity;
                await _layerRepository.UpdateAsync(c.CostLayer, autoSave: true);
                c.Reversed = true;
                await _consumptionRepository.UpdateAsync(c, autoSave: true);
            }
            foreach (var productId in consumptions.Select(c => c.ProductId).Distinct())
            {
                await RefreshPriceAsync(productId);
            }
        }

        // cost for units that appear without a purchase (stocktake gain)
        public async Task<int> GetLatestUnitCostAsync(int productId)
        {
            var query = await _layerRepository.GetQueryableAsync();
            var cost = await query
                .Where(l => l.ProductId == productId)
                .OrderByDescending(l => l.ReceivedAt).ThenByDescending(l => l.Id)
                .Select(l => (int?)l.UnitCost)
                .FirstOrDefaultAsync();
            if (cost != null)
            {
                return cost.Value;
            }
            var product = await _productRepository.FindAsync(productId);
            return OpeningCostFor(product?.Price ?? 0);
        }

        public async Task<bool> RefreshPriceAsync(int productId)
        {
            var query = await _layerRepository.GetQueryableAsync();
            var oldestCost = await query
                .Where(l => l.ProductId == productId && l.QuantityRemaining > 0)
                .OrderBy(l => l.ReceivedAt).ThenBy(l => l.Id)
                .Select(l => (int?)l.UnitCost)
                .FirstOrDefaultAsync();
            if (oldestCost == null)
            {
                return false;               // nothing in stock: keep the last price
            }

            var product = await _productRepository.FindAsync(productId);
            var price = VatMath.PriceFor(oldestCost.Value);
            if (product != null && product.Price != price)
            {
                product.Price = price;
                await _productRepository.UpdateAsync(product, autoSave: true);
                return true;
            }
            return false;
        }

        public async Task<int> RefreshAllPricesAsync()
        {
            var query = await _layerRepository.GetQueryableAsync();
            var ids = await query
                .Where(l => l.QuantityRemaining > 0)
                .Select(l => l.ProductId)
                .Distinct()
                .ToListAsync();
            var changed = 0;
            foreach (var id in ids)
            {
                if (await RefreshPriceAsync(id))
                {
                    changed++;
                }
            }
            return changed;
        }

    }
}