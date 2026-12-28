using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Acme.MyProject.Web.Pages
{
    [Authorize(Roles = "admin")]
    public class TrialBalanceModel : PageModel
    {
        private readonly ILedgerReportAppService _reports;

        public TrialBalanceModel(ILedgerReportAppService reports)
        {
            _reports = reports;
        }

        public void OnGet() { }

        public async Task<IActionResult> OnGetDataAsync(DateTime? asOf)
        {
            var t = await _reports.GetTrialBalanceAsync(asOf);
            return new JsonResult(new
            {
                totalDebit = t.TotalDebit,
                totalCredit = t.TotalCredit,
                balanced = t.IsBalanced,
                rows = t.Rows.Select(r => new
                {
                    code = r.Code,
                    name = r.Name,
                    type = r.Type.ToString(),
                    debit = r.Debit > 0 ? r.Debit : (long?)null,
                    credit = r.Credit > 0 ? r.Credit : (long?)null
                })
            });
        }
    }
}