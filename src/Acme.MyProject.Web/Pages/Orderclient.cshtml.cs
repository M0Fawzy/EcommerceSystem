using Acme.MyProject.Entities;
using Acme.MyProject.Localization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Uow;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject.Web.Pages
{
    [Authorize]
    public class OrderclientModel : PageModel
    {
        private readonly IOrderclientAppService _OrderclientAppService;
        private readonly IReturnRequestAppService _returnAppService;
        private readonly IUnitOfWorkManager _unitOfWorkManager;
        private readonly IStringLocalizer<MyProjectResource> L;

        public OrderclientModel(IOrderclientAppService OrderclientAppService, IUnitOfWorkManager unitOfWorkManager,
            IReturnRequestAppService returnAppService, IStringLocalizer<MyProjectResource> localizer)
        {
            _OrderclientAppService = OrderclientAppService;
            _unitOfWorkManager = unitOfWorkManager;
            _returnAppService = returnAppService;
            L = localizer;
        }

        [TempData] public string? Error { get; set; }

        // OnGetDataAsync and OnPostReturnAsync: exactly as you have them, minus the [Authorize] above OnGetDataAsync
        public async Task<IActionResult> OnGetDataAsync(int pagenumber = 1, int pagesize = 10)
        {
            var (page, size) = PagedJson.Normalize(pagenumber, pagesize);
            var result = await _OrderclientAppService.GetListAsync(new PagedAndSortedResultRequestDto
            {
                SkipCount = (page - 1) * size,
                MaxResultCount = size
            });
            var requests = await _returnAppService.GetMyListAsync();
            var returns = requests.GroupBy(r => r.OrderId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(r => r.Id).First().Status);

            var items = result.Items.Select(o =>
            {
                var hasReturn = returns.TryGetValue(o.Id, out var returnStatus);
                var accepted = o.OrderStatus == Order.Status.Accepted;
                var delivered = o.DeliveryAgentId == null || o.DeliveryStatus == DeliveryStatus.Delivered;
                return new
                {
                    id = o.Id,
                    date = o.Date.ToString("g"),
                    name = o.Name,
                    phoneNumber = o.PhoneNumber,
                    address = o.Address,
                    mapLink = o.MapLink,

                    payment = o.Payment,
                    lines = (o.ProductInfo ?? new List<OrderProductDto>()).Select(k => new
                    {
                        product = k.ProductName,
                        offer = k.OfferName != null ? L["Orders:BundleLabel", k.OfferName].Value : null,
                        quantity = k.Quantity,
                        price = (k.OfferName != null && k.Price == 0) ? L["Orders:Included"].Value : k.Price.ToString(),
                        included = k.OfferName != null && k.Price == 0
                    }),
                    status = L["Orders:Status:" + o.OrderStatus].Value,
                    statusKey = o.OrderStatus.ToString().ToLower(),
                    returnText = accepted && hasReturn ? L["Orders:ReturnStatus:" + returnStatus].Value : null,
                    canReturn = accepted && delivered && (!hasReturn || returnStatus == ReturnStatus.Rejected),
                    returnLabel = L["Orders:Return"].Value
                };
            });
            return PagedJson.Create(items, result.TotalCount, page, size);
        }
        public async Task<IActionResult> OnPostReturnAsync(int orderId, ReturnReason reason, string? note)
        {
            try { await _returnAppService.RequestAsync(orderId, reason, note); }
            catch (UserFriendlyException ex) { Error = ex.Message; }
            return RedirectToPage();
        }
    }
}
