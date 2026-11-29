using Acme.MyProject;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp;
using Acme.MyProject.Web;
using Volo.Abp.Application.Dtos;

namespace Acme.MyProject.Web.Pages
{
    [Authorize(Roles = "admin")]
    public class InventoryModel : PageModel
    {
        private readonly IInventoryAppService _inventoryAppService;
        private readonly IWarehouseAppService _warehouseAppService;
        private readonly IStockMovementAppService _stockMovementAppService;

        public InventoryModel(IInventoryAppService inventoryAppService, IWarehouseAppService warehouseAppService, IStockMovementAppService stockMovementAppService)
        {
            _inventoryAppService = inventoryAppService;
            _warehouseAppService = warehouseAppService;
            _stockMovementAppService = stockMovementAppService;
        }

        
        public List<InventoryDto> AllProducts { get; set; }
        public List<SelectListItem> WarehouseList { get; set; }
        [TempData] public string? Error { get; set; }
        
        public async Task OnGetAsync()
        {
            AllProducts = await _inventoryAppService.GetAllForRestockAsync();
            var warehouses = await _warehouseAppService.GetListAsync();
            WarehouseList = warehouses.Select(w => new SelectListItem { Text = w.Name, Value = w.Id.ToString() }).ToList();
        }
        public async Task<IActionResult> OnGetDataAsync(string? searchString, int pagenumber = 1, int pagesize = 10)
        {
            var (page, size) = PagedJson.Normalize(pagenumber, pagesize);
            var result = await _inventoryAppService.GetListAsync(new GetInventoryListDto
            {
                SearchString = searchString,
                SkipCount = (page - 1) * size,
                MaxResultCount = size
            });
            return PagedJson.Create(result.Items, result.TotalCount, page, size);
        }
        public async Task<IActionResult> OnGetHistoryAsync(int productId)
        {
            var result = await _stockMovementAppService.GetListAsync(new GetStockMovementListDto
            {
                ProductId = productId,
                SkipCount = 0,
                MaxResultCount = 20
            });

            return new JsonResult(result.Items.Select(m => new
            {
                date = m.Date.ToString("g"),
                warehouse = m.WarehouseName,
                type = m.Type.ToString(),
                change = m.Quantity.ToString("+#;-#;0"),
                user = m.UserName,
                orderId = m.OrderId
            }));
        }
        public async Task<IActionResult> OnPostRestockAsync(int productid, int warehouseId, int amount)
        {
            try { await _inventoryAppService.RestockAsync(productid, warehouseId, amount); }
            catch (UserFriendlyException ex) { Error = ex.Message; }
            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostRestockManyAsync(int warehouseId, List<RestockItemDto> items)
        {
            try
            {
                await _inventoryAppService.RestockManyAsync(
                    warehouseId, (items ?? new List<RestockItemDto>()).Where(i => i.Amount != 0).ToList());
            }
            catch (UserFriendlyException ex) { Error = ex.Message; }
            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostStocktakeAsync(int productid, int warehouseId, int counted)
        {
            try { await _inventoryAppService.StocktakeAsync(productid, warehouseId, counted); }
            catch (UserFriendlyException ex) { Error = ex.Message; }
            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostTransferAsync(int productid, int fromWarehouseId, int toWarehouseId, int quantity)
        {
            try { await _inventoryAppService.TransferAsync(productid, fromWarehouseId, toWarehouseId, quantity); }
            catch (UserFriendlyException ex) { Error = ex.Message; }
            return RedirectToPage();
        }
    }
}