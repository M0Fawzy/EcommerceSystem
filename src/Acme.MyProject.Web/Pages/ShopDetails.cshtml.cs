    using Microsoft.AspNetCore.Mvc;
    using Microsoft.AspNetCore.Mvc.RazorPages;
    using System;
    using System.Linq;
    using System.Threading.Tasks;

    namespace Acme.MyProject.Web.Pages
    {
        public class ShopDetailsModel : PageModel
        {
            private readonly IShopAppService _shopAppService;
            private readonly ICartAppService _cartAppService;

            public ShopDetailsModel(IShopAppService shopAppService, ICartAppService cartAppService)
            {
                _shopAppService = shopAppService;
                _cartAppService = cartAppService;
            }

            public ProductDetailsDto Product { get; set; }
            public int CartQuantity { get; set; }

            public async Task<IActionResult> OnGetAsync(int id)
            {
                if (User.IsInRole("admin"))
                {
                    return RedirectToPage("/Product");
                }
                Product = await _shopAppService.GetDetailsAsync(id);
                var cart = await _cartAppService.GetListAsync();
                CartQuantity = cart
                    .Where(c => c.ProductId == id && c.OfferId == null)
                    .Select(c => c.Quantity)
                    .FirstOrDefault();

                return Page();
            }

            public async Task<IActionResult> OnPostAddCartAsync(int id, int quantity)
            {
                if (User.IsInRole("admin"))
                {
                    return BadRequest(new { message = "Non Admins Only." });
                }
                try
                {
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
                if (User.IsInRole("admin"))
                {
                    return BadRequest(new { message = "Non Admins Only." });
                }
                try
                {
                    var c = await _shopAppService.SetCartQuantityAsync(id, quantity);
                    return new JsonResult(new { success = true, count = c });
                }
                catch (Exception ex)
                {
                    return BadRequest(new { message = ex.Message });
                }
            }
            public async Task<IActionResult> OnPostRateAsync(int questionId, int rating)
            {
                if (User.IsInRole("admin"))
                {
                    return BadRequest(new { message = "Non Admins Only." });
                }
                if (User.Identity?.IsAuthenticated != true)
                {
                    return BadRequest(new { message = "Please log in first." });
                }
                try
                {
                    await _shopAppService.RateAsync(questionId, rating);
                    return new JsonResult(new { success = true });
                }
                catch (Exception ex)
                {
                    return BadRequest(new { message = ex.Message });
                }
            }

            public async Task<IActionResult> OnPostAddFeedbackAsync(int id, string text)
            {
                if (User.IsInRole("admin"))
                {
                    return BadRequest(new { message = "Non Admins Only." });
                }
                if (User.Identity?.IsAuthenticated != true)
                {
                    return BadRequest(new { message = "Please log in first." });
                }
                try
                {
                    await _shopAppService.AddFeedbackAsync(id, text);
                    return new JsonResult(new { success = true });
                }
                catch (Exception ex)
                {
                    return BadRequest(new { message = ex.Message });
                }
            }

        }
    }