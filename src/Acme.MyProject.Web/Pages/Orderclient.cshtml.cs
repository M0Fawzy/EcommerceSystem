using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Uow;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject.Web.Pages
{
    public class OrderclientModel : PageModel
    {
        private readonly IOrderclientAppService _OrderclientAppService;
        private readonly IReturnRequestAppService _returnAppService;
        private readonly IUnitOfWorkManager _unitOfWorkManager;
        public OrderclientModel(IOrderclientAppService OrderclientAppService, IUnitOfWorkManager unitOfWorkManager , IReturnRequestAppService returnAppService)
        {
            _OrderclientAppService = OrderclientAppService;
            _unitOfWorkManager = unitOfWorkManager;
            _returnAppService = returnAppService;
        }
        public List<OrderDto> Orders { get; set; }
        public Dictionary<int, ReturnStatus> Returns { get; set; } = new();
        [TempData] public string? Error { get; set; }
        public async Task OnGetAsync()
        {
            Orders = await _OrderclientAppService.GetListAsync();
            var requests = await _returnAppService.GetMyListAsync();
            Returns = requests.GroupBy(r => r.OrderId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(r => r.Id).First().Status);
        }
        public async Task<IActionResult> OnPostReturnAsync(int orderId, ReturnReason reason, string? note)
        {
            try { await _returnAppService.RequestAsync(orderId, reason, note); }
            catch (UserFriendlyException ex) { Error = ex.Message; }
            return RedirectToPage();
        }
    }
}
