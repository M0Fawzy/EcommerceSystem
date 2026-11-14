using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories;
using Acme.MyProject.Entities;
using System.Linq;
using System.Threading.Tasks;

namespace Acme.MyProject.Web.Pages
{
    public class OfferImageModel : PageModel
    {
        private readonly IRepository<Offer, int> _offerRepository;

        public OfferImageModel(IRepository<Offer, int> offerRepository)
        {
            _offerRepository = offerRepository;
        }

        public async Task<IActionResult> OnGetAsync(int id)
        {
            var queryable = await _offerRepository.GetQueryableAsync();
            var offer = await queryable
                .Where(p => p.Id == id)
                .Select(p => new { p.Picture, p.PictureContentType })
                .FirstOrDefaultAsync();

            if (offer?.Picture == null)
            {
                return NotFound();
            }

            return File(offer.Picture, offer.PictureContentType);
        }
    }
}
