using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Uow;

namespace Acme.MyProject.Web.Pages
{
    [Authorize(Roles = AppRoles.Supplier)]
    public class MyPricesModel : PageModel
    {
        private readonly ISupplierPortalAppService _portal;
        private readonly IUnitOfWorkManager _unitOfWorkManager;

        public MyPricesModel(ISupplierPortalAppService portal, IUnitOfWorkManager unitOfWorkManager)
        {
            _portal = portal;
            _unitOfWorkManager = unitOfWorkManager;
        }

        public void OnGet() { }

        public async Task<IActionResult> OnGetDataAsync(string? searchString, int pagenumber = 1, int pagesize = 10)
        {
            var (page, size) = PagedJson.Normalize(pagenumber, pagesize);
            var result = await _portal.GetMyPricesAsync(new GetSupplierPriceListDto
            {
                SearchString = searchString,
                SkipCount = (page - 1) * size,
                MaxResultCount = size
            });
            var items = result.Items.Select(p => new
            {
                productId = p.ProductId,
                name = p.ProductName,
                unitCost = p.UnitCost
            });
            return PagedJson.Create(items, result.TotalCount, page, size);
        }

        public Task<IActionResult> OnPostSaveAsync([FromQuery] int productId, int unitCost)
            => RunAsync(() => _portal.SetPriceAsync(productId, unitCost));

        public Task<IActionResult> OnPostRemoveAsync([FromQuery] int productId)
            => RunAsync(() => _portal.RemovePriceAsync(productId));

        private async Task<IActionResult> RunAsync(Func<Task> action)
        {
            try
            {
                await action();
                await _unitOfWorkManager.Current.CompleteAsync();
                return new JsonResult(new { success = true });
            }
            catch (UserFriendlyException ex) { return BadRequest(new { message = ex.Message }); }
            catch (EntityNotFoundException) { return BadRequest(new { message = "Product not found" }); }
        }
    }
}