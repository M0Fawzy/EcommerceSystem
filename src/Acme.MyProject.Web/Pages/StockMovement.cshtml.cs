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
        private readonly IProductAppService _productAppService;

        public StockMovementModel(IAdminOrderAppService AdminorderAppService, IStockMovementAppService stockMovementAppService, IProductAppService productAppService, IWarehouseAppService warehouseAppService)
        {
            _AdminorderAppService = AdminorderAppService;

            _stockMovementAppService = stockMovementAppService;
            _productAppService = productAppService;
            _warehouseAppService = warehouseAppService;
        }

        public PagedResultDto<StockMovementDto> Stocks { get; set; }
        public List<SelectListItem> ProductList { get; set; }
        public List<SelectListItem> TypeList { get; set; }
        public int? SelectedProductId { get; set; }
        public StockMovementType? SelectedType { get; set; }
        public List<SelectListItem> WarehouseList { get; set; }
        public int? SelectedWarehouseId { get; set; }


        public int CurrentPage { get; set; }
        public int PageSize { get; set; }
        public int TotalPages { get; set; }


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
        public async Task OnGetAsync(StockMovementType? type, int? productId, int? warehouseId, int pagenumber = 1, int pagesize = 10)
        {
            SelectedProductId = productId;
            SelectedType = type;
            CurrentPage = pagenumber;
            PageSize = pagesize;

            var products = await _productAppService.GetListAsync();
            ProductList = products.Select(p => new SelectListItem
            {
                Text = p.Name,
                Value = p.Id.ToString(),
                Selected = p.Id == productId
            }).ToList();

            TypeList = System.Enum.GetValues<StockMovementType>().Select(t => new SelectListItem
            {
                Text = t.ToString(),
                Value = t.ToString(),
                Selected = t == type
            }).ToList();

            Stocks = await _stockMovementAppService.GetListAsync(new GetStockMovementListDto
            {
                Type = type,
                ProductId = productId,
                WarehouseId = warehouseId,
                SkipCount = (pagenumber - 1) * pagesize,
                MaxResultCount = pagesize
            });
            SelectedWarehouseId = warehouseId;
            var warehouses = await _warehouseAppService.GetListAsync();
            WarehouseList = warehouses.Select(w => new SelectListItem
            {
                Text = w.Name,
                Value = w.Id.ToString(),
                Selected = w.Id == warehouseId
            }).ToList();
            TotalPages = (int)Math.Ceiling(Stocks.TotalCount / (double)pagesize);
        }
    }
}