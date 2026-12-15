using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject.Web.Pages
{
    [Authorize(Roles = "admin")]
    public class ReportsModel : PageModel
    {
        private readonly IReportAppService _reportAppService;

        public ReportsModel(IReportAppService reportAppService)
        {
            _reportAppService = reportAppService;
        }

        public void OnGet() { }

        public async Task<IActionResult> OnGetSalesAsync(DateTime from, DateTime to, ReportGroupBy groupBy)
        {
            try
            {
                var r = await _reportAppService.GetSalesReportAsync(from, to, groupBy);
                return new JsonResult(new
                {
                    summary = r.Summary,
                    points = r.Points.Select(p => new
                    {
                        label = p.Label,
                        grossSales = p.GrossSales,
                        returns = p.Returns,
                        netSales = p.NetSales,
                        costOfGoods = p.CostOfGoods,
                        grossProfit = p.GrossProfit,
                        orders = p.Orders
                    }),
                    top = r.TopProducts.Select(t => new { name = t.Name, units = t.Units, revenue = t.Revenue })
                });
            }
            catch (UserFriendlyException ex) { return BadRequest(new { message = ex.Message }); }
        }

        public async Task<IActionResult> OnGetForecastAsync(ReportGroupBy period, int periods)
        {
            try
            {
                var f = await _reportAppService.GetForecastAsync(period, periods);
                return new JsonResult(new
                {
                    total = f.TotalForecastRevenue,
                    periodDays = f.PeriodDays,
                    rows = f.Rows.Select(r => new
                    {
                        name = r.Name,
                        unitsInWindow = r.UnitsInWindow,
                        expectedUnits = r.ExpectedUnits,
                        averageUnitPrice = r.AverageUnitPrice,
                        forecastRevenue = r.ForecastRevenue,
                        currentStock = r.CurrentStock,
                        shortfall = r.Shortfall
                    })
                });
            }
            catch (UserFriendlyException ex) { return BadRequest(new { message = ex.Message }); }
        }
    }
}