using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp;

namespace Acme.MyProject.Web.Pages
{
    [Authorize(Roles = "admin")]
    public class CarrierModel : PageModel
    {
        private readonly ICarrierAppService _carrierAppService;

        public CarrierModel(ICarrierAppService carrierAppService)
        {
            _carrierAppService = carrierAppService;
        }

        public List<CarrierDto> Carriers { get; set; }
        [TempData] public string? Error { get; set; }

        public async Task OnGetAsync()
        {
            Carriers = await _carrierAppService.GetListAsync();
        }

        public async Task<IActionResult> OnPostCreateAsync(string name, string? phone, string? address)
        {
            try
            {
                await _carrierAppService.CreateAsync(new CreateEditCarrierDto
                {
                    Name = name,
                    Phone = phone,
                    Address = address,
                    IsActive = true
                });
            }
            catch (UserFriendlyException ex) { Error = ex.Message; }
            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostEditAsync(int id, string name, string? phone, string? address, bool isActive)
        {
            try
            {
                await _carrierAppService.UpdateAsync(id, new CreateEditCarrierDto
                {
                    Name = name,
                    Phone = phone,
                    Address = address,
                    IsActive = isActive
                });
            }
            catch (UserFriendlyException ex) { Error = ex.Message; }
            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostDeleteAsync([FromQuery] int id)
        {
            try { await _carrierAppService.DeleteAsync(id); }
            catch (UserFriendlyException ex) { Error = ex.Message; }
            return RedirectToPage();
        }
    }
}