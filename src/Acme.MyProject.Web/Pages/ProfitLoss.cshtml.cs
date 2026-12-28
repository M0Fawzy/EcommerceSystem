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
    public class ProfitLossModel : PageModel
    {
        private readonly ILedgerReportAppService _reports;

        public ProfitLossModel(ILedgerReportAppService reports)
        {
            _reports = reports;
        }

        public void OnGet() { }

        public async Task<IActionResult> OnGetDataAsync(DateTime from, DateTime to)
        {
            try
            {
                var p = await _reports.GetProfitLossAsync(from, to);
                return new JsonResult(new
                {
                    lines = p.Lines.Select(l => new { label = l.Label, amount = l.Amount, total = l.IsTotal, deduction = l.IsDeduction }),
                    grossMargin = p.GrossMarginPercent,
                    netMargin = p.NetMarginPercent
                });
            }
            catch (UserFriendlyException ex) { return BadRequest(new { message = ex.Message }); }
        }
    }
}