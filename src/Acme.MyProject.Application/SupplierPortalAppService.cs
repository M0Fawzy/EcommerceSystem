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

namespace Acme.MyProject
{
    [Authorize(Roles = AppRoles.Supplier)]
    public class SupplierPortalAppService : ApplicationService, ISupplierPortalAppService
    {
        private readonly IRepository<Supplier, int> _supplierRepository;
        private readonly IRepository<SupplierProduct, int> _supplierProductRepository;
        private readonly IRepository<Product, int> _productRepository;
        private readonly IRepository<Purchase, int> _purchaseRepository;
        private readonly IRepository<SupplierPayment, int> _paymentRepository;

        public SupplierPortalAppService(
            IRepository<Supplier, int> supplierRepository,
            IRepository<SupplierProduct, int> supplierProductRepository,
            IRepository<Product, int> productRepository,
            IRepository<Purchase, int> purchaseRepository,
            IRepository<SupplierPayment, int> paymentRepository)
        {
            _supplierRepository = supplierRepository;
            _supplierProductRepository = supplierProductRepository;
            _productRepository = productRepository;
            _purchaseRepository = purchaseRepository;
            _paymentRepository = paymentRepository;
        }

        public async Task<PagedResultDto<SupplierPriceDto>> GetMyPricesAsync(GetSupplierPriceListDto input)
        {
            var supplier = await GetCurrentSupplierAsync();
            var products = await _productRepository.GetQueryableAsync();
            IQueryable<Product> query = products;
            if (!string.IsNullOrWhiteSpace(input.SearchString))
            {
                query = query.Where(p => p.Name.Contains(input.SearchString));
            }

            var total = await query.CountAsync();
            var page = await query
                .OrderBy(p => p.Name).ThenBy(p => p.Id)
                .Skip(input.SkipCount).Take(input.MaxResultCount)
                .Select(p => new { p.Id, p.Name })
                .ToListAsync();

            var ids = page.Select(p => p.Id).ToList();
            var priceQuery = await _supplierProductRepository.GetQueryableAsync();
            var prices = await priceQuery
                .Where(sp => sp.SupplierId == supplier.Id && ids.Contains(sp.ProductId))
                .Select(sp => new { sp.ProductId, sp.UnitCost })
                .ToListAsync();

            var items = page.Select(p => new SupplierPriceDto
            {
                ProductId = p.Id,
                ProductName = p.Name ?? "",
                UnitCost = prices.FirstOrDefault(x => x.ProductId == p.Id)?.UnitCost
            }).ToList();

            return new PagedResultDto<SupplierPriceDto>(total, items);
        }

        public async Task SetPriceAsync(int productId, int unitCost)
        {
            var supplier = await GetCurrentSupplierAsync();
            if (!supplier.IsActive)
            {
                throw new UserFriendlyException("Your supplier account is not active");
            }
            if (unitCost <= 0 || unitCost > FinanceConsts.MaxUnitCost)
            {
                throw new UserFriendlyException($"The price must be between 1 and {FinanceConsts.MaxUnitCost}");
            }
            if (!await _productRepository.AnyAsync(p => p.Id == productId))
            {
                throw new EntityNotFoundException(typeof(Product), productId);
            }

            // the supplier id comes from the logged-in user, never from the request
            var existing = await _supplierProductRepository.FindAsync(
                sp => sp.SupplierId == supplier.Id && sp.ProductId == productId);
            if (existing == null)
            {
                await _supplierProductRepository.InsertAsync(new SupplierProduct
                {
                    SupplierId = supplier.Id,
                    ProductId = productId,
                    UnitCost = unitCost
                }, autoSave: true);
            }
            else
            {
                existing.UnitCost = unitCost;
                await _supplierProductRepository.UpdateAsync(existing, autoSave: true);
            }
        }

        public async Task RemovePriceAsync(int productId)
        {
            var supplier = await GetCurrentSupplierAsync();
            var existing = await _supplierProductRepository.FindAsync(
                sp => sp.SupplierId == supplier.Id && sp.ProductId == productId);
            if (existing != null)
            {
                await _supplierProductRepository.DeleteAsync(existing, autoSave: true);
            }
        }

        public async Task<PagedResultDto<SupplierPurchaseDto>> GetMyPurchasesAsync(PagedAndSortedResultRequestDto input)
        {
            var supplier = await GetCurrentSupplierAsync();
            var query = await _purchaseRepository.GetQueryableAsync();

            // only this supplier's purchases: this filter is the security boundary
            var mine = query.Where(p => p.SupplierId == supplier.Id);
            var total = await mine.CountAsync();
            var purchases = await mine
                .Include(p => p.Lines).ThenInclude(l => l.Product)
                .OrderByDescending(p => p.Date).ThenByDescending(p => p.Id)
                .Skip(input.SkipCount).Take(input.MaxResultCount)
                .ToListAsync();

            var items = purchases.Select(p => new SupplierPurchaseDto
            {
                Id = p.Id,
                Date = p.Date,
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
            }).ToList();

            return new PagedResultDto<SupplierPurchaseDto>(total, items);
        }

        public async Task<int> GetMyDebtAsync()
        {
            var supplier = await GetCurrentSupplierAsync();
            var purchases = await _purchaseRepository.GetQueryableAsync();
            var bought = await purchases.Where(p => p.SupplierId == supplier.Id).SumAsync(p => p.Total);
            var payments = await _paymentRepository.GetQueryableAsync();
            var paid = await payments.Where(p => p.SupplierId == supplier.Id).SumAsync(p => p.Amount);
            return bought - paid;
        }

        private async Task<Supplier> GetCurrentSupplierAsync()
        {
            var uid = CurrentUser.Id;
            var supplier = await _supplierRepository.FindAsync(s => s.UserId == uid);
            if (supplier == null)
            {
                throw new UserFriendlyException("Your supplier account was not found");
            }
            return supplier;
        }
    }
}