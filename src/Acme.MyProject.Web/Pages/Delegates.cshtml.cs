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
    public class DelegatesModel : PageModel
    {
        private readonly IDeliveryAgentAppService _agentAppService;

        public DelegatesModel(IDeliveryAgentAppService agentAppService)
        {
            _agentAppService = agentAppService;
        }

        public List<DeliveryAgentDto> Agents { get; set; }
        [TempData] public string? Error { get; set; }

        public async Task OnGetAsync()
        {
            Agents = await _agentAppService.GetListAsync();
        }

        public async Task<IActionResult> OnGetHandoversAsync(int id)
        {
            var items = await _agentAppService.GetHandoversAsync(id);
            return new JsonResult(items.Select(h => new
            {
                date = h.Date.ToString("g"),
                amount = h.Amount,
                note = h.Note
            }));
        }

        // BusinessException also covers identity errors such as a weak password or a taken username
        public async Task<IActionResult> OnPostCreateAsync(string userName, string? name, string email,
            string? phone, string password, string? vehicle, string? plateNumber)
        {
            try
            {
                await _agentAppService.CreateAsync(new CreateDeliveryAgentDto
                {
                    UserName = userName,
                    Name = name,
                    Email = email,
                    Phone = phone,
                    Password = password,
                    Vehicle = vehicle,
                    PlateNumber = plateNumber
                });
            }
            catch (BusinessException ex) { Error = ex.Message; }
            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostEditAsync(int id, string? name, string? phone,
            string? vehicle, string? plateNumber, bool isActive)
        {
            try
            {
                await _agentAppService.UpdateAsync(id, new UpdateDeliveryAgentDto
                {
                    Name = name,
                    Phone = phone,
                    Vehicle = vehicle,
                    PlateNumber = plateNumber,
                    IsActive = isActive
                });
            }
            catch (BusinessException ex) { Error = ex.Message; }
            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostHandoverAsync(int id, int amount, string? note)
        {
            try { await _agentAppService.RecordHandoverAsync(id, amount, note); }
            catch (BusinessException ex) { Error = ex.Message; }
            return RedirectToPage();
        }
    }
}