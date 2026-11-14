using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories;
using Acme.MyProject.Entities;
using System.Linq;
using System.Threading.Tasks;

namespace Acme.MyProject.Web.Pages
{
    public class ProductImageModel : PageModel
    {
        private readonly IRepository<Product, int> _productRepository;

        public ProductImageModel(IRepository<Product, int> productRepository)
        {
            _productRepository = productRepository;
        }

        public async Task<IActionResult> OnGetAsync(int id)
        {
            var queryable = await _productRepository.GetQueryableAsync();
            var product = await queryable
                .Where(p => p.Id == id)
                .Select(p => new { p.Picture, p.PictureContentType })
                .FirstOrDefaultAsync();

            if (product?.Picture == null)
            {
                return NotFound();
            }

            return File(product.Picture, product.PictureContentType);
        }
    }
}