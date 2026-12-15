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
    public class CashBookModel : PageModel
    {
        private readonly IFinanceAppService _financeAppService;

        public CashBookModel(IFinanceAppService financeAppService)
        {
            _financeAppService = financeAppService;
        }

        [TempData] public string? Error { get; set; }

        public void OnGet() { }

        public async Task<IActionResult> OnGetTotalsAsync(DateTime? from, DateTime? to)
        {
            var s = await _financeAppService.GetSummaryAsync(from, to);
            return new JsonResult(new
            {
                tci = s.TotalIn,
                tco = s.TotalOut,
                ncf = s.NetCashFlow,
                opening = s.OpeningBalance,
                closing = s.ClosingBalance
            });
        }

        public async Task<IActionResult> OnGetDataAsync(DateTime? from, DateTime? to, CashDirection? direction,
            int pagenumber = 1, int pagesize = 10)
        {
            var (page, size) = PagedJson.Normalize(pagenumber, pagesize);
            var result = await _financeAppService.GetListAsync(new GetFinanceEntryListDto
            {
                From = from,
                To = to,
                Direction = direction,
                SkipCount = (page - 1) * size,
                MaxResultCount = size
            });
            var items = result.Items.Select(e => new
            {
                date = e.Date.ToString("g"),
                category = e.Category.ToString(),
                description = e.Description,
                incoming = e.Direction == CashDirection.In ? e.Amount : (int?)null,
                outgoing = e.Direction == CashDirection.Out ? e.Amount : (int?)null,
                balance = e.BalanceAfter
            });
            return PagedJson.Create(items, result.TotalCount, page, size);
        }

        public async Task<IActionResult> OnPostAddAsync(bool isRevenue, int amount, string? description)
        {
            try
            {
                await _financeAppService.AddManualAsync(new CreateFinanceEntryDto
                {
                    IsRevenue = isRevenue,
                    Amount = amount,
                    Description = description
                });
            }
            catch (BusinessException ex) { Error = ex.Message; }
            return RedirectToPage();
        }
    }
}