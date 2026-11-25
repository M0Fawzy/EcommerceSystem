using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Uow;

namespace Acme.MyProject.Web.Pages
{
    public class CartModel : PageModel
    {
        private readonly ICartAppService _cartAppService;
        private readonly IWalletAppService _walletAppService;
        private readonly IUnitOfWorkManager _unitOfWorkManager;
        public CartModel(ICartAppService cartAppService, IWalletAppService walletAppService, IUnitOfWorkManager unitOfWorkManager)
        {
            _cartAppService = cartAppService;
            _walletAppService = walletAppService;
            _unitOfWorkManager = unitOfWorkManager;
        }
        public List<CartDto> Carts { get; set; }
        public int WalletBalance { get; set; }

        public async Task OnGetAsync()
        {
            Carts = await _cartAppService.GetListAsync();
            if (User.Identity?.IsAuthenticated == true)
            {
                WalletBalance = await _walletAppService.GetBalanceAsync();
            }
        }
        public async Task<IActionResult> OnPostCheckoutAsync(string Name, string Address, string Payment, string MapLink, string PhoneNumber) {
            if (User.Identity?.IsAuthenticated != true)
            {
                return Redirect("/Account/Login?returnUrl=/Cart");
            }
            await _cartAppService.Checkout(Name, Address, Payment, MapLink, PhoneNumber);
            return RedirectToPage();
        }
        public async Task<IActionResult> OnPostDeleteAsync([FromQuery] int id)
        {
            await _cartAppService.DeleteAsync(id);
            await _unitOfWorkManager.Current.CompleteAsync();
            return new JsonResult(new { success = true });
        }
    }
}
