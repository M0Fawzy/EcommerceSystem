using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;

namespace Acme.MyProject.Web.Pages
{
    [Authorize(Roles = AppRoles.Supplier)]
    public class MyPurchasesModel : PageModel
    {
        private readonly ISupplierPortalAppService _portal;

        public MyPurchasesModel(ISupplierPortalAppService portal)
        {
            _portal = portal;
        }

        public int Debt { get; set; }

        public async Task OnGetAsync()
        {
            Debt = await _portal.GetMyDebtAsync();
        }

        public async Task<IActionResult> OnGetDataAsync(int pagenumber = 1, int pagesize = 10)
        {
            var (page, size) = PagedJson.Normalize(pagenumber, pagesize);
            var result = await _portal.GetMyPurchasesAsync(new PagedAndSortedResultRequestDto
            {
                SkipCount = (page - 1) * size,
                MaxResultCount = size
            });
            var items = result.Items.Select(p => new
            {
                id = p.Id,
                date = p.Date.ToString("g"),
                lines = p.Lines.Select(l => l.Quantity + "x " + l.ProductName + " @ " + l.UnitCost + " (VAT " + l.Vat + ")"),
                subtotal = p.Subtotal,
                vat = p.VatAmount,
                total = p.Total,
                downPayment = p.DownPaymentAmount + " (" + p.DownPaymentPercent + "%)"
            });
            return PagedJson.Create(items, result.TotalCount, page, size);
        }
    }
}