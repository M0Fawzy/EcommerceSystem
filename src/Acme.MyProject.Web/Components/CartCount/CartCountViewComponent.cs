using Microsoft.AspNetCore.Mvc;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.Users;

namespace Acme.MyProject.Web.Components.CartCount
{
    public class CartCountViewComponent : AbpViewComponent
    {
        private readonly ICartAppService _cartAppService;
        private readonly ICurrentUser _currentUser;

        public CartCountViewComponent(ICartAppService cartAppService, ICurrentUser currentUser)
        {
            _cartAppService = cartAppService;
            _currentUser = currentUser;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            if (_currentUser.IsAuthenticated && _currentUser.IsInRole("admin") || _currentUser.IsInRole(AppRoles.Delegate) || _currentUser.IsInRole(AppRoles.Supplier))
            {
                return Content(string.Empty);
            }

            var carts = await _cartAppService.GetListAsync();
            var total = carts.Sum(c => c.Quantity);

            return View(total);
        }
    }
}