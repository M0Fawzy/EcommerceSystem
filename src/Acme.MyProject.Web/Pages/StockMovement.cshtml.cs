using Acme.MyProject.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject.Web.Pages
{
    [Authorize(Roles = "admin")]
    public class StockMovementModel : PageModel
    {
        private readonly IAdminOrderAppService _AdminorderAppService;
        private readonly IWarehouseAppService _warehouseAppService;
        private readonly IStockMovementAppService _stockMovementAppService;
        private readonly IInventoryAppService _inventoryAppService;
        private readonly IPurchaseAppService _purchaseAppService;

        public StockMovementModel(IAdminOrderAppService AdminorderAppService, IStockMovementAppService stockMovementAppService,
            IInventoryAppService inventoryAppService, IWarehouseAppService warehouseAppService, IPurchaseAppService purchaseAppService)
        {
            _AdminorderAppService = AdminorderAppService;
            _stockMovementAppService = stockMovementAppService;
            _inventoryAppService = inventoryAppService;
            _warehouseAppService = warehouseAppService;
            _purchaseAppService = purchaseAppService;
        }

        public List<SelectListItem> ProductList { get; set; }
        public List<SelectListItem> TypeList { get; set; }
        public List<SelectListItem> WarehouseList { get; set; }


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
        public async Task<IActionResult> OnGetOrderAsync(int id)
        {
            var order = await _AdminorderAppService.GetAsync(id);
            return new JsonResult(new
            {
                id = order.Id,
                date = order.Date.ToString("g"),
                name = order.Name,
                phoneNumber = order.PhoneNumber,
                address = order.Address,
                mapLink = order.MapLink,
                payment = order.Payment,
                status = order.OrderStatus.ToString(),
                carrier = order.CarrierName,
                carrierPhone = order.CarrierPhone,
                lines = (order.ProductInfo ?? new List<OrderProductDto>()).Select(k => new
                {
                    product = k.ProductName,
                    offer = k.OfferName,
                    quantity = k.Quantity,
                    price = k.Price
                })
            });
        }
        public async Task OnGetAsync()
        {
            var products = await _inventoryAppService.GetAllForRestockAsync();
            ProductList = products.Select(p => new SelectListItem { Text = p.ProductName, Value = p.ProductId.ToString() }).ToList();
            TypeList = System.Enum.GetValues<StockMovementType>()
                .Select(t => new SelectListItem { Text = t.ToString(), Value = t.ToString() }).ToList();
            var warehouses = await _warehouseAppService.GetListAsync();
            WarehouseList = warehouses.Select(w => new SelectListItem { Text = w.Name, Value = w.Id.ToString() }).ToList();
        }

        public async Task<IActionResult> OnGetDataAsync(StockMovementType? type, int? productId, int? warehouseId,
            int pagenumber = 1, int pagesize = 10)
        {
            var (page, size) = PagedJson.Normalize(pagenumber, pagesize);
            var result = await _stockMovementAppService.GetListAsync(new GetStockMovementListDto
            {
                Type = type,
                ProductId = productId,
                WarehouseId = warehouseId,
                SkipCount = (page - 1) * size,
                MaxResultCount = size
            });
            var items = result.Items.Select(m => new
            {
                date = m.Date.ToString("g"),
                productName = m.ProductName,
                warehouseName = m.WarehouseName,
                type = m.Type.ToString(),
                change = m.Quantity.ToString("+#;-#;0"),
                userName = m.UserName,
                purchaseId = m.PurchaseId,
                orderId = m.OrderId
            });
            return PagedJson.Create(items, result.TotalCount, page, size);
        }
    }
}