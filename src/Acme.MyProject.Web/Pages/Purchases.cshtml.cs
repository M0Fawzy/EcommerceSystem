using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Uow;

namespace Acme.MyProject.Web.Pages
{
    [Authorize(Roles = "admin")]
    public class PurchasesModel : PageModel
    {
        private readonly IPurchaseAppService _purchaseAppService;
        private readonly ISupplierAppService _supplierAppService;
        private readonly IWarehouseAppService _warehouseAppService;
        private readonly IInventoryAppService _inventoryAppService;
        private readonly IUnitOfWorkManager _unitOfWorkManager;

        public PurchasesModel(IPurchaseAppService purchaseAppService, ISupplierAppService supplierAppService,
            IWarehouseAppService warehouseAppService, IInventoryAppService inventoryAppService,
            IUnitOfWorkManager unitOfWorkManager)
        {
            _purchaseAppService = purchaseAppService;
            _supplierAppService = supplierAppService;
            _warehouseAppService = warehouseAppService;
            _inventoryAppService = inventoryAppService;
            _unitOfWorkManager = unitOfWorkManager;
        }

        public List<SelectListItem> SupplierList { get; set; }
        public List<SelectListItem> WarehouseList { get; set; }

        public async Task OnGetAsync()
        {
            var suppliers = await _supplierAppService.GetListAsync();
            SupplierList = suppliers.Where(s => s.IsActive)
                .Select(s => new SelectListItem { Text = s.Name, Value = s.Id.ToString() }).ToList();
            var warehouses = await _warehouseAppService.GetListAsync();
            WarehouseList = warehouses.Select(w => new SelectListItem { Text = w.Name, Value = w.Id.ToString() }).ToList();
        }

        public async Task<IActionResult> OnGetDataAsync(int pagenumber = 1, int pagesize = 10)
        {
            var (page, size) = PagedJson.Normalize(pagenumber, pagesize);
            var result = await _purchaseAppService.GetListAsync(new PagedAndSortedResultRequestDto
            {
                SkipCount = (page - 1) * size,
                MaxResultCount = size
            });
            var items = result.Items.Select(p => new
            {
                id = p.Id,
                date = p.Date.ToString("g"),
                supplier = p.SupplierName,
                warehouse = p.WarehouseName,
                subtotal = p.Subtotal,
                vat = p.VatAmount,
                total = p.Total,
                downPayment = p.DownPaymentAmount + " (" + p.DownPaymentPercent + "%)"
            });
            return PagedJson.Create(items, result.TotalCount, page, size);
        }

        // every product, so the admin can type a cost for any of them
        public async Task<IActionResult> OnGetProductsAsync()
        {
            var items = await _inventoryAppService.GetAllForRestockAsync();
            return new JsonResult(items.Select(i => new { productId = i.ProductId, name = i.ProductName, stock = i.CurrentStock }));
        }

        public async Task<IActionResult> OnGetReceiptAsync(int id)
        {
            var r = await _purchaseAppService.GetAsync(id);
            return new JsonResult(new
            {
                id = r.Id,
                date = r.Date.ToString("g"),
                supplier = r.SupplierName,
                warehouse = r.WarehouseName,
                subtotal = r.Subtotal,
                vat = r.VatAmount,
                total = r.Total,
                downPayment = r.DownPaymentAmount + " (" + r.DownPaymentPercent + "%)",
                lines = r.Lines.Select(l => new
                {
                    product = l.ProductName,
                    quantity = l.Quantity,
                    unitCost = l.UnitCost,
                    vat = l.Vat,
                    total = l.LineTotal
                })
            });
        }

        public async Task<IActionResult> OnPostCreateAsync([FromBody] CreatePurchaseDto input)
        {
            try
            {
                var id = await _purchaseAppService.CreateAsync(input);
                await _unitOfWorkManager.Current.CompleteAsync();
                return new JsonResult(new { success = true, id });
            }
            catch (UserFriendlyException ex) { return BadRequest(new { message = ex.Message }); }
            catch (EntityNotFoundException) { return BadRequest(new { message = "Supplier or warehouse not found" }); }
        }
    }
}