using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories;
using Acme.MyProject.Entities;
using System.Linq;
using System.Threading.Tasks;

namespace Acme.MyProject.Web.Pages
{
    public class ProductGalleryImageModel : PageModel
    {
        private readonly IRepository<ProductImage, int> _productImageRepository;

        public ProductGalleryImageModel(IRepository<ProductImage, int> productImageRepository)
        {
            _productImageRepository = productImageRepository;
        }

        public async Task<IActionResult> OnGetAsync(int id)
        {
            var queryable= await _productImageRepository.GetQueryableAsync();
            var image = await queryable
    .Where(i => i.Id == id)
    .Select(i => new { i.Picture, i.PictureContentType })
    .FirstOrDefaultAsync();

            if (image?.Picture == null)
            {
                return NotFound();
            }

            return File(image.Picture, image.PictureContentType ?? "image/jpeg");
        }
    }
}
