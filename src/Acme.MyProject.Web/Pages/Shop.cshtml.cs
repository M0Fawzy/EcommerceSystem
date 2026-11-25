using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Uow;

namespace Acme.MyProject.Web.Pages
{
    public class ShopModel : PageModel
    {
        private readonly ICartAppService _cartAppService;
        private readonly ICategoryAppService _categoryAppService;

        private readonly IUnitOfWorkManager _unitOfWorkManager;
        private readonly IProductAppService _productAppService;
        private readonly IShopAppService _shopAppService;
        public ShopModel(ICartAppService cartAppService, IUnitOfWorkManager unitOfWorkManager, ICategoryAppService categoryAppService, IProductAppService productAppService, IShopAppService shopAppService)
        {
            _cartAppService = cartAppService;
            _unitOfWorkManager = unitOfWorkManager;
            _categoryAppService = categoryAppService;
            _productAppService = productAppService;
            _shopAppService = shopAppService;

        }
        public List<ProductDto> products { get; set; }
        public List<ProductDto> search { get; set; }
        public List<SelectListItem> CategoryList { get; set; }
        public Dictionary<int, int> CartQuantities { get; set; } = new();

        public async Task<IActionResult> OnGetAsync(string searchString, int? filterString)
        {
            if (User.IsInRole("admin"))
            {
                return RedirectToPage("/Product");
            }

            await PopulateCategoryListAsync(filterString);

            products = await _productAppService.GetListAsync();
            search = await _shopAppService.GetListAsync(new GetProductListDto { FilterString=filterString,SearchString=searchString});
            var cart = await _cartAppService.GetListAsync();
            CartQuantities = cart
                .Where(c => c.OfferId == null)
                .ToDictionary(c => c.ProductId, c => c.Quantity);
            return Page();
        }

        private async Task PopulateCategoryListAsync(int? selectedId)
        {
            var categories = await _categoryAppService.GetListAsync(new PagedAndSortedResultRequestDto { MaxResultCount = 1000 });
            CategoryList = categories.Items.Select(c => new SelectListItem { Text = c.Name, Value = c.Id.ToString(), Selected = c.Id == selectedId }).ToList();
        }

        public async Task <IActionResult> OnPostAddCartAsync(int id, int quantity) {
            if (User.IsInRole("admin"))
            {
                return BadRequest(new { message = "Non Admins Only." });
            }
            try
            {
                
                if (!ModelState.IsValid)
                    return BadRequest(new { message = "Please fix the highlighted fields." });
               var c= await _shopAppService.AddCart(id, quantity);

                return new JsonResult(new { success = true,count=c });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
        public async Task<IActionResult> OnPostSetCartQuantityAsync(int id, int quantity)
        {
            if (User.IsInRole("admin"))
            {
                return BadRequest(new { message = "Non Admins Only." });
            }
            try
            {

                if (!ModelState.IsValid)
                    return BadRequest(new { message = "Please fix the highlighted fields." });
                var c = await _shopAppService.SetCartQuantityAsync(id, quantity);

                return new JsonResult(new { success = true, count = c });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        public async Task<IActionResult> OnPostAddOfferCartAsync(int OfferId, int quantity)
        {
            if (User.IsInRole("admin"))
            {
                return BadRequest(new { message = "Non Admins Only." });
            }
            try
            {

                if (!ModelState.IsValid)
                    return BadRequest(new { message = "Please fix the highlighted fields." });
                var c = await _shopAppService.AddOfferToCart(OfferId, quantity);

                return new JsonResult(new { success = true, count = c });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}
