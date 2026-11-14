using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp;

namespace Acme.MyProject.Web.Pages
{
    [Authorize(Roles = "admin")]
    public class WarehouseModel : PageModel
    {
        private readonly IWarehouseAppService _warehouseAppService;

        public WarehouseModel(IWarehouseAppService warehouseAppService)
        {
            _warehouseAppService = warehouseAppService;
        }

        public List<WarehouseDto> Warehouses { get; set; }
        [TempData] public string? Error { get; set; }

        public async Task OnGetAsync()
        {
            Warehouses = await _warehouseAppService.GetListAsync();
        }

        public async Task<IActionResult> OnGetStockAsync(int id)
        {
            var items = await _warehouseAppService.GetStockAsync(id);
            return new JsonResult(items.Select(i => new { product = i.ProductName, quantity = i.Quantity }));
        }

        public async Task<IActionResult> OnPostCreateAsync(string name)
        {
            try { await _warehouseAppService.CreateAsync(name); }
            catch (UserFriendlyException ex) { Error = ex.Message; }
            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostDeleteAsync([FromQuery] int id)
        {
            try { await _warehouseAppService.DeleteAsync(id); }
            catch (UserFriendlyException ex) { Error = ex.Message; }
            return RedirectToPage();
        }
    }
}