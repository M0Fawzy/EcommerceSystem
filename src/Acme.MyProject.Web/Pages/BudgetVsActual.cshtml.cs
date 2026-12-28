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
    public class BudgetVsActualModel : PageModel
    {
        private readonly IBudgetAppService _budgetAppService;

        public BudgetVsActualModel(IBudgetAppService budgetAppService)
        {
            _budgetAppService = budgetAppService;
        }

        public int Year { get; set; }
        public int Month { get; set; }

        public void OnGet()
        {
            Year = DateTime.Now.Year;
            Month = DateTime.Now.Month;
        }

        public async Task<IActionResult> OnGetDataAsync(int year, int fromMonth, int toMonth)
        {
            try
            {
                var c = await _budgetAppService.GetComparisonAsync(year, fromMonth, toMonth);
                return new JsonResult(new
                {
                    plannedProfit = c.PlannedProfit,
                    actualProfit = c.ActualProfit,
                    rows = c.Rows.Select(r => new
                    {
                        account = r.Name,
                        type = r.Type.ToString(),
                        planned = r.Planned,
                        actual = r.Actual,
                        variance = r.Variance,
                        percent = r.VariancePercent,
                        favorable = r.Favorable
                    }),
                    months = c.Months.Select(m => new { month = m.Month, planned = m.PlannedProfit, actual = m.ActualProfit })
                });
            }
            catch (UserFriendlyException ex) { return BadRequest(new { message = ex.Message }); }
        }
    }
}