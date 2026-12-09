using Acme.MyProject.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;

namespace Acme.MyProject.Web.Pages
{
    public class ShopModel : PageModel
    {
        private const int PageSize = 12;     // 3 rows of 4 cards

        private readonly ICartAppService _cartAppService;
        private readonly ICategoryAppService _categoryAppService;
        private readonly IShopAppService _shopAppService;
        private readonly IStringLocalizer<MyProjectResource> L;

        public ShopModel(ICartAppService cartAppService, ICategoryAppService categoryAppService,
            IShopAppService shopAppService, IStringLocalizer<MyProjectResource> localizer)
        {
            _cartAppService = cartAppService;
            _categoryAppService = categoryAppService;
            _shopAppService = shopAppService;
            L = localizer;
        }

        public List<SelectListItem> CategoryList { get; set; }
        public string? SearchString { get; set; }

        public async Task<IActionResult> OnGetAsync(string? searchString, int? filterString)
        {
            if (User.IsInRole("admin"))
            {
                return RedirectToPage("/Product");
            }
            if(User.IsInRole("delegate"))
            {
                return RedirectToPage("/Deliveries");
            }
            SearchString = searchString;
            await PopulateCategoryListAsync(filterString);
            return Page();
        }

        public async Task<IActionResult> OnGetDataAsync(string? searchString, int? filterString, int pagenumber = 1)
        {
            if (User.IsInRole("admin") && !User.IsInRole("delegate"))
            {
                return BadRequest(new { message = "Non Admins and Delegates Only." });
            }
            
            

            var page = Math.Max(1, pagenumber);
            var result = await _shopAppService.GetListAsync(new GetProductListDto
            {
                SearchString = searchString,
                FilterString = filterString,
                SkipCount = (page - 1) * PageSize,
                MaxResultCount = PageSize
            });

            var cart = await _cartAppService.GetListAsync();
            var quantities = cart.Where(c => c.OfferId == null).ToDictionary(c => c.ProductId, c => c.Quantity);
            var currency = L["Shop:Currency"].Value;

            var items = result.Items.Select(p =>
            {
                quantities.TryGetValue(p.Id, out var qty);
                return new
                {
                    id = p.Id,
                    name = p.Name,
                    description = p.Description,
                    price = p.Price.ToString("0.00") + " " + currency,
                    stock = p.CurrentStock,
                    qty,
                    rating = p.AverageRating,
                    ratingCount = p.RatingCount
                };
            });
            return PagedJson.Create(items, result.TotalCount, page, PageSize);
        }

        private async Task PopulateCategoryListAsync(int? selectedId)
        {
            var categories = await _categoryAppService.GetListAsync(new PagedAndSortedResultRequestDto { MaxResultCount = 1000 });
            CategoryList = categories.Items
                .Select(c => new SelectListItem { Text = c.Name, Value = c.Id.ToString(), Selected = c.Id == selectedId })
                .ToList();
        }

        public async Task<IActionResult> OnPostAddCartAsync(int id, int quantity)
        {
            if (User.IsInRole("admin") && !User.IsInRole("delegate"))
            {
                return BadRequest(new { message = "Non Admins and Delegates Only." });
            }
            try
            {
                if (!ModelState.IsValid)
                    return BadRequest(new { message = "Please fix the highlighted fields." });
                var c = await _shopAppService.AddCart(id, quantity);
                return new JsonResult(new { success = true, count = c });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        public async Task<IActionResult> OnPostSetCartQuantityAsync(int id, int quantity)
        {
            if (User.IsInRole("admin") && !User.IsInRole("delegate"))
            {
                return BadRequest(new { message = "Non Admins and Delegates Only." });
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
            if (User.IsInRole("admin") && !User.IsInRole("delegate"))
            {
                return BadRequest(new { message = "Non Admins and Delegates Only." });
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