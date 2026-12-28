using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp;

namespace Acme.MyProject.Web.Pages
{
    [Authorize(Roles = "admin")]
    public class LedgerSetupModel : PageModel
    {
        private readonly ILedgerSetupAppService _setupAppService;

        public LedgerSetupModel(ILedgerSetupAppService setupAppService)
        {
            _setupAppService = setupAppService;
        }

        [TempData] public string? Info { get; set; }
        [TempData] public string? Error { get; set; }

        public void OnGet() { }

        public async Task<IActionResult> OnGetProposalAsync()
        {
            var p = await _setupAppService.GetProposalAsync();
            var f = p.Figures;
            return new JsonResult(new
            {
                started = p.Started,
                startedOn = p.StartedOn?.ToString("g"),
                cash = f.Cash,
                inventory = f.Inventory,
                receivable = f.DelegateReceivable,
                payable = f.AccountsPayable,
                wallets = f.CustomerWallets,
                fees = f.AccruedTripFees,
                prepay = f.CustomerPrepayments
            });
        }

        public async Task<IActionResult> OnGetTieOutAsync()
        {
            var rows = await _setupAppService.GetTieOutAsync();
            return new JsonResult(rows.Select(r => new { account = r.Account, ledger = r.Ledger, system = r.System, difference = r.Difference }));
        }

        public async Task<IActionResult> OnPostOpeningAsync(int vatInput, int vatPayable)
        {
            try
            {
                await _setupAppService.PostOpeningAsync(new PostOpeningDto { VatInput = vatInput, VatPayable = vatPayable });
                Info = "The books were started";
            }
            catch (BusinessException ex) { Error = ex.Message; }
            return RedirectToPage();
        }
    }
}