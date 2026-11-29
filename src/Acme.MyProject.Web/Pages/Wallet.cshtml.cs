using Acme.MyProject.Localization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;

namespace Acme.MyProject.Web.Pages
{
    [Authorize]
    public class WalletModel : PageModel
    {
        private readonly IWalletAppService _walletAppService;
        private readonly IStringLocalizer<MyProjectResource> L;

        public WalletModel(IWalletAppService walletAppService, IStringLocalizer<MyProjectResource> localizer)
        {
            _walletAppService = walletAppService;
            L = localizer;
        }

        public int Balance { get; set; }

        public async Task OnGetAsync()
        {
            Balance = await _walletAppService.GetBalanceAsync();
        }

        public async Task<IActionResult> OnGetDataAsync(int pagenumber = 1, int pagesize = 10)
        {
            var (page, size) = PagedJson.Normalize(pagenumber, pagesize);
            var result = await _walletAppService.GetTransactionsAsync(new PagedAndSortedResultRequestDto
            {
                SkipCount = (page - 1) * size,
                MaxResultCount = size
            });
            var items = result.Items.Select(t => new
            {
                date = t.Date.ToString("g"),
                type = L["Wallet:Type:" + t.Type].Value,      // localized on the server, like Orderclient
                amount = t.Amount.ToString("+#;-#;0"),
                balanceAfter = t.BalanceAfter,
                orderId = t.OrderId
            });
            return PagedJson.Create(items, result.TotalCount, page, size);
        }
    }
}