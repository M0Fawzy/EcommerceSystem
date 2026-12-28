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
    public class VatReturnModel : PageModel
    {
        private readonly IVatAppService _vatAppService;

        public VatReturnModel(IVatAppService vatAppService)
        {
            _vatAppService = vatAppService;
        }

        public int Year { get; set; }
        public int Month { get; set; }
        [TempData] public string? Info { get; set; }
        [TempData] public string? Error { get; set; }

        public void OnGet()
        {
            var lastMonth = DateTime.Now.AddMonths(-1);       // the month that normally gets filed now
            Year = lastMonth.Year;
            Month = lastMonth.Month;
        }

        public async Task<IActionResult> OnGetPreviewAsync(int year, int month)
        {
            try
            {
                var p = await _vatAppService.GetPreviewAsync(year, month);
                return new JsonResult(new
                {
                    output = p.OutputVat,
                    input = p.InputVat,
                    credit = p.CreditBroughtForward,
                    pay = p.NetToPay,
                    carry = p.CreditCarriedForward,
                    settled = p.Settled
                });
            }
            catch (UserFriendlyException ex) { return BadRequest(new { message = ex.Message }); }
        }

        public async Task<IActionResult> OnGetHistoryAsync()
        {
            var items = await _vatAppService.GetHistoryAsync();
            return new JsonResult(items.Select(s => new
            {
                period = s.Month + "/" + s.Year,
                date = s.Date.ToString("g"),
                output = s.OutputVat,
                input = s.InputVat,
                credit = s.CreditBroughtForward,
                paid = s.NetPaid,
                carried = s.CreditCarriedForward
            }));
        }

        public async Task<IActionResult> OnPostSettleAsync(int year, int month)
        {
            try
            {
                var p = await _vatAppService.SettleAsync(year, month);
                Info = p.NetToPay > 0
                    ? $"VAT return {month}/{year} settled: {p.NetToPay} paid"
                    : $"VAT return {month}/{year} settled: nothing to pay, credit of {p.CreditCarriedForward} carried forward";
            }
            catch (BusinessException ex) { Error = ex.Message; }
            return RedirectToPage();
        }
    }
}