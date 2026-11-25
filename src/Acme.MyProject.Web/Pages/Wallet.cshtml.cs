using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Threading.Tasks;

namespace Acme.MyProject.Web.Pages
{
    [Authorize]
    public class WalletModel : PageModel
    {
        private readonly IWalletAppService _walletAppService;

        public WalletModel(IWalletAppService walletAppService)
        {
            _walletAppService = walletAppService;
        }

        public WalletDto Wallet { get; set; }

        public async Task OnGetAsync()
        {
            Wallet = await _walletAppService.GetAsync();
        }
    }
}