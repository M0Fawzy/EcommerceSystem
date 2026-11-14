using Microsoft.AspNetCore.Mvc;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Users;
namespace Acme.MyProject.Web.Components.OfferCarousel
{
    public class OfferCarouselViewComponent:AbpViewComponent
    {
        private readonly IOfferAppService _offerAppService;
        private readonly ICurrentUser _currentUser;


        public OfferCarouselViewComponent(IOfferAppService offerAppService, ICurrentUser currentUser)
        {
            _offerAppService = offerAppService;
            _currentUser = currentUser;
        }
        
        public async Task<IViewComponentResult> InvokeAsync()
        {
            if (!_currentUser.IsAuthenticated || _currentUser.IsInRole("admin"))
            {
                return Content(string.Empty);
            }

            var offers = await _offerAppService.GetListAsync();

            if (offers == null || !offers.Any())
            {
                return Content(string.Empty);
            }
            return View(offers);
        }
    }
}
