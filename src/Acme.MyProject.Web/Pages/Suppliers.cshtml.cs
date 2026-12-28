using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp;

namespace Acme.MyProject.Web.Pages
{
    [Authorize(Roles = "admin")]
    public class SuppliersModel : PageModel
    {
        private readonly ISupplierAppService _supplierAppService;

        public SuppliersModel(ISupplierAppService supplierAppService)
        {
            _supplierAppService = supplierAppService;
        }

        public List<SupplierDto> Suppliers { get; set; }
        [TempData] public string? Error { get; set; }

        public async Task OnGetAsync()
        {
            Suppliers = await _supplierAppService.GetListAsync();
        }

        public async Task<IActionResult> OnGetPaymentsAsync(int id)
        {
            var items = await _supplierAppService.GetPaymentsAsync(id);
            return new JsonResult(items.Select(p => new
            {
                date = p.Date.ToString("g"),
                type = p.Type.ToString(),
                amount = p.Amount,
                purchaseId = p.PurchaseId,
                note = p.Note
            }));
        }

        public async Task<IActionResult> OnPostCreateAsync(string name, string? phone, string? address)
        {
            try
            {
                await _supplierAppService.CreateAsync(new CreateEditSupplierDto
                {
                    Name = name,
                    Phone = phone,
                    Address = address,
                    IsActive = true
                });
            }
            catch (BusinessException ex) { Error = ex.Message; }
            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostEditAsync(int id, string name, string? phone, string? address, bool isActive)
        {
            try
            {
                await _supplierAppService.UpdateAsync(id, new CreateEditSupplierDto
                {
                    Name = name,
                    Phone = phone,
                    Address = address,
                    IsActive = isActive
                });
            }
            catch (BusinessException ex) { Error = ex.Message; }
            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostDeleteAsync([FromQuery] int id)
        {
            try { await _supplierAppService.DeleteAsync(id); }
            catch (BusinessException ex) { Error = ex.Message; }
            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostPayDebtAsync(int id, int amount, string? note)
        {
            try { await _supplierAppService.PayDebtAsync(id, amount, note); }
            catch (BusinessException ex) { Error = ex.Message; }
            return RedirectToPage();
        }
    }
}