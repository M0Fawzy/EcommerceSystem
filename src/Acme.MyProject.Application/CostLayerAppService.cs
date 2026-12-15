using Acme.MyProject.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject
{
    [Authorize(Roles = "admin")]
    public class CostLayerAppService : ApplicationService, ICostLayerAppService
    {
        private readonly IRepository<Inventory, int> _inventoryRepository;
        private readonly IRepository<CostLayer, int> _layerRepository;
        private readonly CostLayerRecorder _recorder;

        public CostLayerAppService(IRepository<Inventory, int> inventoryRepository,
            IRepository<CostLayer, int> layerRepository, CostLayerRecorder recorder)
        {
            _inventoryRepository = inventoryRepository;
            _layerRepository = layerRepository;
            _recorder = recorder;
        }

        public async Task<OpeningCostsResultDto> CreateOpeningLayersAsync()
        {
            var inventoryQuery = await _inventoryRepository.GetQueryableAsync();
            var inventories = await inventoryQuery.Include(i => i.Product).ToListAsync();

            var layerQuery = await _layerRepository.GetQueryableAsync();
            var held = await layerQuery
                .GroupBy(l => l.ProductId)
                .Select(g => new { Id = g.Key, Qty = g.Sum(l => l.QuantityRemaining) })
                .ToListAsync();

            var created = 0;
            foreach (var inv in inventories)
            {
                var gap = inv.CurrentStock - (held.FirstOrDefault(h => h.Id == inv.ProductId)?.Qty ?? 0);
                if (gap <= 0)
                {
                    continue;
                }
                await _recorder.AddAsync(inv.ProductId, gap,
                    CostLayerRecorder.OpeningCostFor(inv.Product.Price), CostLayerSource.Opening);
                created++;
            }
            var changed = await _recorder.RefreshAllPricesAsync();
            return new OpeningCostsResultDto { LayersCreated = created, PricesChanged = changed };
        }


        public async Task<List<CostLayerDto>> GetLayersAsync(int productId)
        {
            var query = await _layerRepository.GetQueryableAsync();
            return await query
                .Where(l => l.ProductId == productId)
                .OrderBy(l => l.ReceivedAt).ThenBy(l => l.Id)        // the order FIFO consumes them
                .Select(l => new CostLayerDto
                {
                    Source = l.Source,
                    ReceivedAt = l.ReceivedAt,
                    QuantityReceived = l.QuantityReceived,
                    QuantityRemaining = l.QuantityRemaining,
                    UnitCost = l.UnitCost,
                    PurchaseId = l.PurchaseLine != null ? l.PurchaseLine.PurchaseId : (int?)null
                })
                .ToListAsync();
        }
    }
}