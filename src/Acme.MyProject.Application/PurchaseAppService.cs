using Acme.MyProject.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System;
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
    public class PurchaseAppService : ApplicationService, IPurchaseAppService
    {
        private readonly IRepository<Purchase, int> _purchaseRepository;
        private readonly IRepository<SupplierPayment, int> _paymentRepository;
        private readonly IRepository<Supplier, int> _supplierRepository;
        private readonly IRepository<Warehouse, int> _warehouseRepository;
        private readonly IRepository<Inventory, int> _inventoryRepository;
        private readonly IRepository<Product, int> _productRepository;
        private readonly StockMovementRecorder _stockMovementRecorder;
        private readonly CostLayerRecorder _costLayerRecorder;
        private readonly FinanceRecorder _financeRecorder;
        private readonly JournalPoster _journalPoster;

        public PurchaseAppService(
            IRepository<Purchase, int> purchaseRepository,
            IRepository<SupplierPayment, int> paymentRepository,
            IRepository<Supplier, int> supplierRepository,
            IRepository<Warehouse, int> warehouseRepository,
            IRepository<Inventory, int> inventoryRepository,
            IRepository<Product, int> productRepository,
            StockMovementRecorder stockMovementRecorder,
            CostLayerRecorder costLayerRecorder,
            FinanceRecorder financeRecorder,
            JournalPoster journalPoster)
        {
            _purchaseRepository = purchaseRepository;
            _paymentRepository = paymentRepository;
            _supplierRepository = supplierRepository;
            _warehouseRepository = warehouseRepository;
            _inventoryRepository = inventoryRepository;
            _productRepository = productRepository;
            _stockMovementRecorder = stockMovementRecorder;
            _costLayerRecorder = costLayerRecorder;
            _financeRecorder = financeRecorder;
            _journalPoster = journalPoster;
        }

        public async Task<int> CreateAsync(CreatePurchaseDto input)
        {
            // ---------- validate everything first: nothing is written until all checks pass ----------
            if (input.Items == null || input.Items.Count == 0)
            {
                throw new UserFriendlyException("Choose at least one product");
            }
            if (input.Items.Any(i => i.Quantity <= 0 || i.Quantity > FinanceConsts.MaxQuantity))
            {
                throw new UserFriendlyException($"Every quantity must be between 1 and {FinanceConsts.MaxQuantity}");
            }
            if (input.Items.Any(i => i.UnitCost <= 0 || i.UnitCost > FinanceConsts.MaxUnitCost))
            {
                throw new UserFriendlyException($"Every unit cost must be between 1 and {FinanceConsts.MaxUnitCost}");
            }
            var ids = input.Items.Select(i => i.ProductId).ToList();
            if (ids.Distinct().Count() != ids.Count)
            {
                throw new UserFriendlyException("A product appears more than once");
            }
            if (input.DownPaymentPercent < 0 || input.DownPaymentPercent > 100)
            {
                throw new UserFriendlyException("The down payment must be between 0 and 100 percent");
            }

            var supplier = await _supplierRepository.FindAsync(input.SupplierId);
            if (supplier == null)
            {
                throw new EntityNotFoundException(typeof(Supplier), input.SupplierId);
            }
            if (!supplier.IsActive)
            {
                throw new UserFriendlyException("Choose an active supplier");
            }
            if (!await _warehouseRepository.AnyAsync(w => w.Id == input.WarehouseId))
            {
                throw new EntityNotFoundException(typeof(Warehouse), input.WarehouseId);
            }

            var products = await _productRepository.GetListAsync(p => ids.Contains(p.Id));
            if (products.Count != ids.Count)
            {
                throw new UserFriendlyException("One of the selected products was not found");
            }

            var inventoryQuery = await _inventoryRepository.GetQueryableAsync();
            var inventories = await inventoryQuery.Where(i => ids.Contains(i.ProductId)).ToListAsync();
            if (inventories.Count != ids.Count)
            {
                throw new UserFriendlyException("An inventory record is missing");
            }

            // ---------- compute the receipt on the server ----------
            // the typed unit cost INCLUDES VAT: split it per unit, so every unit's cost in the cost layers is exact
            var lines = new List<PurchaseLine>();
            long subtotal = 0;
            long vatTotal = 0;
            foreach (var item in input.Items)
            {
                var unitVat = VatMath.VatIn(item.UnitCost);
                var netUnit = item.UnitCost - unitVat;
                long net = (long)netUnit * item.Quantity;
                long vat = (long)unitVat * item.Quantity;
                subtotal += net;
                vatTotal += vat;
                lines.Add(new PurchaseLine
                {
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    UnitCost = netUnit,             // price without VAT: this is what the cost layers use
                    Vat = (int)vat,
                    LineTotal = (int)(net + vat)    // with VAT: the typed price times the quantity
                });
            }

            long total = subtotal + vatTotal;
            if (total > int.MaxValue)
            {
                throw new UserFriendlyException("The purchase is too large");
            }
            // round the down payment once; the debt is total minus this, so the two always add up
            long downPayment = (total * input.DownPaymentPercent + 50) / 100;

            // ---------- write ----------
            var purchase = new Purchase
            {
                SupplierId = supplier.Id,
                WarehouseId = input.WarehouseId,
                Date = DateTime.Now,
                Subtotal = (int)subtotal,
                VatAmount = (int)vatTotal,
                Total = (int)total,
                DownPaymentPercent = input.DownPaymentPercent,
                DownPaymentAmount = (int)downPayment,
                Lines = lines
            };
            await _purchaseRepository.InsertAsync(purchase, autoSave: true);

            foreach (var line in purchase.Lines)
            {
                var inventory = inventories.First(i => i.ProductId == line.ProductId);
                await _stockMovementRecorder.ApplyAsync(
                    inventory, input.WarehouseId, line.Quantity, StockMovementType.Receipt, purchaseId: purchase.Id);

                await _costLayerRecorder.AddAsync(line.ProductId, line.Quantity, line.UnitCost,
                 CostLayerSource.Purchase, line.Id);                     // also refreshes the price
            }

            await _journalPoster.PostPurchaseAsync(purchase);               // the purchase entry first

            if (downPayment > 0)
            {
                var payment = await _paymentRepository.InsertAsync(new SupplierPayment
                {
                    SupplierId = supplier.Id,
                    PurchaseId = purchase.Id,
                    Type = SupplierPaymentType.DownPayment,
                    Amount = (int)downPayment,
                    Date = DateTime.Now,
                    RecordedByUserId = CurrentUser.Id
                }, autoSave: true);
                await _financeRecorder.RecordOutAsync(FinanceCategory.SupplierPayment, payment.Amount,
                    $"Down payment, receipt #{purchase.Id}", payment.Id);
                await _journalPoster.PostSupplierPaymentAsync(payment);     // then the payment entry
            }

            return purchase.Id;
        }

        public async Task<PagedResultDto<PurchaseDto>> GetListAsync(PagedAndSortedResultRequestDto input)
        {
            var query = await _purchaseRepository.GetQueryableAsync();
            var total = await query.CountAsync();
            var items = await query
                .OrderByDescending(p => p.Date).ThenByDescending(p => p.Id)
                .Skip(input.SkipCount).Take(input.MaxResultCount)
                .Select(p => new PurchaseDto
                {
                    Id = p.Id,
                    Date = p.Date,
                    SupplierName = p.Supplier.Name,
                    WarehouseName = p.Warehouse.Name,
                    Subtotal = p.Subtotal,
                    VatAmount = p.VatAmount,
                    Total = p.Total,
                    DownPaymentPercent = p.DownPaymentPercent,
                    DownPaymentAmount = p.DownPaymentAmount
                })
                .ToListAsync();
            return new PagedResultDto<PurchaseDto>(total, items);
        }

        public async Task<PurchaseDetailsDto> GetAsync(int id)
        {
            var query = await _purchaseRepository.GetQueryableAsync();
            var p = await query
                .Include(x => x.Supplier)
                .Include(x => x.Warehouse)
                .Include(x => x.Lines).ThenInclude(l => l.Product)
                .FirstOrDefaultAsync(x => x.Id == id);
            if (p == null)
            {
                throw new EntityNotFoundException(typeof(Purchase), id);
            }
            return new PurchaseDetailsDto
            {
                Id = p.Id,
                Date = p.Date,
                SupplierName = p.Supplier.Name,
                WarehouseName = p.Warehouse.Name,
                Subtotal = p.Subtotal,
                VatAmount = p.VatAmount,
                Total = p.Total,
                DownPaymentPercent = p.DownPaymentPercent,
                DownPaymentAmount = p.DownPaymentAmount,
                Lines = (p.Lines ?? new List<PurchaseLine>()).Select(l => new SupplierPurchaseLineDto
                {
                    ProductName = l.Product.Name ?? "",
                    Quantity = l.Quantity,
                    UnitCost = l.UnitCost,
                    Vat = l.Vat,
                    LineTotal = l.LineTotal
                }).ToList()
            };
        }
    }
}