using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp;

namespace Acme.MyProject.Web.Pages
{
    [Authorize(Roles = "admin")]
    public class TripFeesModel : PageModel
    {
        private readonly ITripFeeAppService _tripFeeAppService;

        public TripFeesModel(ITripFeeAppService tripFeeAppService)
        {
            _tripFeeAppService = tripFeeAppService;
        }

        public int Year { get; set; }
        public int Month { get; set; }
        [TempData] public string? Info { get; set; }
        [TempData] public string? Error { get; set; }

        public void OnGet()
        {
            Year = DateTime.Now.Year;
            Month = DateTime.Now.Month;
        }

        public async Task<IActionResult> OnGetUnsettledAsync(int year, int month)
        {
            try
            {
                var lines = await _tripFeeAppService.GetUnsettledAsync(year, month);
                return new JsonResult(lines.Select(l => new
                {
                    type = l.PartyType.ToString(),
                    name = l.Name,
                    trips = l.Trips,
                    amount = l.Amount
                }));
            }
            catch (UserFriendlyException ex) { return BadRequest(new { message = ex.Message }); }
        }

        public async Task<IActionResult> OnGetHistoryAsync()
        {
            var items = await _tripFeeAppService.GetHistoryAsync();
            return new JsonResult(items.Select(s => new
            {
                date = s.Date.ToString("g"),
                type = s.PartyType.ToString(),
                name = s.Name,
                period = s.Month + "/" + s.Year,
                trips = s.TripCount,
                amount = s.Amount
            }));
        }

        public async Task<IActionResult> OnPostSettleAsync(int year, int month)
        {
            try
            {
                var r = await _tripFeeAppService.SettleAsync(year, month);
                Info = r.Parties == 0
                    ? "Nothing to settle"
                    : $"Paid {r.Amount} for {r.Trips} trips to {r.Parties} delegates and carriers";
            }
            catch (BusinessException ex) { Error = ex.Message; }
            return RedirectToPage();
        }
    }
}