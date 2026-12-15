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
        private readonly IRepository <Product, int> _productRepository;
        private readonly IRepository<Purchase, int> _purchaseRepository;
        private readonly IRepository<SupplierPayment, int> _paymentRepository;
        private readonly IRepository<Supplier, int> _supplierRepository;
        private readonly IRepository<SupplierProduct, int> _supplierProductRepository;
        private readonly IRepository<Warehouse, int> _warehouseRepository;
        private readonly IRepository<Inventory, int> _inventoryRepository;
        private readonly StockMovementRecorder _stockMovementRecorder;
        private readonly CostLayerRecorder _costLayerRecorder;
        private readonly FinanceRecorder _financeRecorder;

        public PurchaseAppService(
            IRepository<Product, int> productRepository,
            IRepository<Purchase, int> purchaseRepository,
            IRepository<SupplierPayment, int> paymentRepository,
            IRepository<Supplier, int> supplierRepository,
            IRepository<SupplierProduct, int> supplierProductRepository,
            IRepository<Warehouse, int> warehouseRepository,
            IRepository<Inventory, int> inventoryRepository,
            StockMovementRecorder stockMovementRecorder,
            CostLayerRecorder costLayerRecorder,
            FinanceRecorder financeRecorder)
        {
            _productRepository = productRepository;
            _purchaseRepository = purchaseRepository;
            _paymentRepository = paymentRepository;
            _supplierRepository = supplierRepository;
            _supplierProductRepository = supplierProductRepository;
            _warehouseRepository = warehouseRepository;
            _inventoryRepository = inventoryRepository;
            _stockMovementRecorder = stockMovementRecorder;
            _costLayerRecorder = costLayerRecorder;
            _financeRecorder = financeRecorder;
        }

        public async Task<PurchaseDetailsDto> GetAsync(int id)
        {
            var query = await _purchaseRepository.GetQueryableAsync();
            var p = await query
                .Include(x => x.Supplier).ThenInclude(s => s.User)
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
                SupplierName = p.Supplier.User.Name ?? p.Supplier.User.UserName,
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
        public async Task<List<SupplierPriceForPurchaseDto>> GetSupplierPricesAsync(int supplierId)
        {
            var query = await _supplierProductRepository.GetQueryableAsync();
            return await query
                .Where(sp => sp.SupplierId == supplierId)
                .OrderBy(sp => sp.Product.Name)
                .Select(sp => new SupplierPriceForPurchaseDto
                {
                    ProductId = sp.ProductId,
                    ProductName = sp.Product.Name ?? "",
                    UnitCost = sp.UnitCost
                })
                .ToListAsync();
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

            var priceQuery = await _supplierProductRepository.GetQueryableAsync();
            var prices = await priceQuery
                .Where(sp => sp.SupplierId == supplier.Id && ids.Contains(sp.ProductId))
                .Include(sp => sp.Product)
                .ToListAsync();

            var inventoryQuery = await _inventoryRepository.GetQueryableAsync();
            var inventories = await inventoryQuery.Where(i => ids.Contains(i.ProductId)).ToListAsync();
            if (inventories.Count != ids.Count)
            {
                throw new UserFriendlyException("An inventory record is missing");
            }

            // ---------- compute the receipt from the server's own prices ----------
            var lines = new List<PurchaseLine>();
            long subtotal = 0;
            long vatTotal = 0;
            foreach (var item in input.Items)
            {
                var price = prices.FirstOrDefault(p => p.ProductId == item.ProductId);
                if (price == null)
                {
                    throw new UserFriendlyException("This supplier has no price for one of the selected products");
                }
                if (price.UnitCost != item.ExpectedUnitCost)
                {
                    throw new UserFriendlyException(
                        $"{price.Product.Name}: the supplier changed the price. Reload and review the purchase");
                }

                long net = (long)price.UnitCost * item.Quantity;
                long unitVat = ((long)price.UnitCost * FinanceConsts.VatPercent + 50) / 100;   // rounded per unit
                long vat = unitVat * item.Quantity;
                subtotal += net;
                vatTotal += vat;
                lines.Add(new PurchaseLine
                {
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    UnitCost = price.UnitCost,          // copied: the receipt never changes later
                    Vat = (int)vat,
                    LineTotal = (int)(net + vat)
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

                var landed = line.UnitCost + line.Vat / line.Quantity;      // exact: VAT was rounded per unit
                await _costLayerRecorder.AddAsync(line.ProductId, line.Quantity, landed,
                    CostLayerSource.Purchase, line.Id);                     // this also refreshes the price
            }

            foreach (var item in input.Items)
            {
                var inventory = inventories.First(i => i.ProductId == item.ProductId);
                await _stockMovementRecorder.ApplyAsync(
                    inventory, input.WarehouseId, item.Quantity, StockMovementType.Receipt, purchaseId: purchase.Id);
            }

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
                    SupplierName = p.Supplier.User.Name ?? p.Supplier.User.UserName,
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
    }
}