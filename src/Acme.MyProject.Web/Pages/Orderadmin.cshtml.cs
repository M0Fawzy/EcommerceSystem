using Acme.MyProject.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Acme.MyProject.Web;
using Volo.Abp.Uow;

namespace Acme.MyProject.Web.Pages
{
    [Authorize(Roles = "admin")]
    public class OrderadminModel : PageModel
    {
        private readonly IAdminOrderAppService _AdminorderAppService;
        private readonly IReturnRequestAppService _returnAppService;
        private readonly ICarrierAppService _carrierAppService;
        private readonly IDeliveryAgentAppService _agentAppService;

        private readonly IUnitOfWorkManager _unitOfWorkManager;
        public OrderadminModel(IAdminOrderAppService AdminorderAppService, IUnitOfWorkManager unitOfWorkManager, IReturnRequestAppService returnAppService, ICarrierAppService carrierAppService, IDeliveryAgentAppService agentAppService)
        {
            _AdminorderAppService = AdminorderAppService;
            _unitOfWorkManager = unitOfWorkManager;
            _returnAppService = returnAppService;
            _carrierAppService = carrierAppService;
            _agentAppService = agentAppService;
        }
        public List<ReturnRequestDto> ReturnRequests { get; set; }
        public List<SelectListItem> CarrierList { get; set; }
        public List<SelectListItem> AgentList { get; set; }
        [TempData] public string? Error { get; set; }
        public async Task OnGetAsync()
        {
            ReturnRequests = await _returnAppService.GetListAsync();
            var carriers = await _carrierAppService.GetListAsync();
            CarrierList = carriers.Where(c => c.IsActive)
                .Select(c => new SelectListItem { Text = c.Name, Value = c.Id.ToString() }).ToList();
            var agents = await _agentAppService.GetListAsync();
            AgentList = agents.Where(a => a.IsActive)
                .Select(a => new SelectListItem
                {
                    Text = string.IsNullOrWhiteSpace(a.Name) ? a.UserName : a.Name,
                    Value = a.Id.ToString()
                }).ToList();
        }

        public async Task<IActionResult> OnGetDataAsync(int pagenumber = 1, int pagesize = 10)
        {
            var (page, size) = PagedJson.Normalize(pagenumber, pagesize);
            var result = await _AdminorderAppService.GetListAsync(new PagedAndSortedResultRequestDto
            {
                SkipCount = (page - 1) * size,
                MaxResultCount = size
            });
            var items = result.Items.Select(o => new
            {
                id = o.Id,
                date = o.Date.ToString("g"),
                name = o.Name,
                phoneNumber = o.PhoneNumber,
                address = o.Address,
                mapLink = o.MapLink,
                agent = o.DeliveryAgentName,
                deliveryStatus = o.DeliveryAgentId != null ? o.DeliveryStatus.ToText() : null,
                payment = o.Payment,
                lines = (o.ProductInfo ?? new List<OrderProductDto>()).Select(k => new
                {
                    product = k.ProductName,
                    offer = k.OfferName,
                    quantity = k.Quantity,
                    price = k.Price
                }),
                carrier = o.CarrierName,
                status = o.OrderStatus.ToString(),
                statusKey = o.OrderStatus.ToString().ToLower(),
                isPending = o.OrderStatus == Order.Status.Pending
            });
            return PagedJson.Create(items, result.TotalCount, page, size);
        }


        public async Task<IActionResult> OnPostAcceptAsync(int id, int? carrierId, int? deliveryAgentId)
        {
            try { await _AdminorderAppService.AcceptAsync(id, carrierId, deliveryAgentId); }
            catch (UserFriendlyException ex) { Error = ex.Message; }
            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostAcceptReturnAsync(int id, int carrierId)
        {
            try { await _returnAppService.AcceptAsync(id, carrierId); }
            catch (UserFriendlyException ex) { Error = ex.Message; }
            return RedirectToPage();
        }
        public async Task<IActionResult> OnPostRejectAsync([FromQuery] int id)
        {
            await _AdminorderAppService.RejectAsync(id);
            
            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostRejectReturnAsync([FromQuery] int id)
        {
            await _returnAppService.RejectAsync(id);
           
            return RedirectToPage();
        }
    }
}
