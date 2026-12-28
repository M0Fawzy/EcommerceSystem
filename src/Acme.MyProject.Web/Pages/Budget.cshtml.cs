using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Uow;

namespace Acme.MyProject.Web.Pages
{
    [Authorize(Roles = "admin")]
    public class BudgetModel : PageModel
    {
        private readonly IBudgetAppService _budgetAppService;
        private readonly IUnitOfWorkManager _unitOfWorkManager;

        public BudgetModel(IBudgetAppService budgetAppService, IUnitOfWorkManager unitOfWorkManager)
        {
            _budgetAppService = budgetAppService;
            _unitOfWorkManager = unitOfWorkManager;
        }

        public int Year { get; set; }

        public void OnGet()
        {
            Year = DateTime.Now.Year;
        }

        public async Task<IActionResult> OnGetGridAsync(int year)
        {
            try { return Grid(await _budgetAppService.GetBudgetAsync(year)); }
            catch (UserFriendlyException ex) { return BadRequest(new { message = ex.Message }); }
        }

        public async Task<IActionResult> OnGetSuggestAsync(int year, int percent)
        {
            try { return Grid(await _budgetAppService.GetSuggestionAsync(year, percent)); }
            catch (UserFriendlyException ex) { return BadRequest(new { message = ex.Message }); }
        }

        public async Task<IActionResult> OnPostSaveAsync([FromBody] SaveBudgetDto input)
        {
            try
            {
                await _budgetAppService.SaveBudgetAsync(input);
                await _unitOfWorkManager.Current.CompleteAsync();
                return new JsonResult(new { success = true });
            }
            catch (UserFriendlyException ex) { return BadRequest(new { message = ex.Message }); }
        }

        private static IActionResult Grid(BudgetGridDto g) => new JsonResult(new
        {
            year = g.Year,
            rows = g.Rows.Select(r => new { id = r.AccountId, code = r.Code, name = r.Name, type = r.Type.ToString(), months = r.Months })
        });
    }
}