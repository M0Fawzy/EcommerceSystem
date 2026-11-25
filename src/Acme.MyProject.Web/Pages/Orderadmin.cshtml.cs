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
using Volo.Abp.Uow;

namespace Acme.MyProject.Web.Pages
{
    [Authorize(Roles = "admin")]
    public class OrderadminModel : PageModel
    {
        private readonly IAdminOrderAppService _AdminorderAppService;
        private readonly IReturnRequestAppService _returnAppService;
        private readonly ICarrierAppService _carrierAppService;

        private readonly IUnitOfWorkManager _unitOfWorkManager;
        public OrderadminModel(IAdminOrderAppService AdminorderAppService, IUnitOfWorkManager unitOfWorkManager, IReturnRequestAppService returnAppService, ICarrierAppService carrierAppService)
        {
            _AdminorderAppService = AdminorderAppService;
            _unitOfWorkManager = unitOfWorkManager;
            _returnAppService = returnAppService;
            _carrierAppService = carrierAppService;
        }
        public List<OrderDto> OrderList { get; set; }
        public List<ReturnRequestDto> ReturnRequests { get; set; }
        public List<SelectListItem> CarrierList { get; set; }
        [TempData] public string? Error { get; set; }
        public async Task OnGetAsync()
        {
            OrderList = await _AdminorderAppService.GetListAsync();
            ReturnRequests = await _returnAppService.GetListAsync();
            var carriers = await _carrierAppService.GetListAsync();
            CarrierList = carriers.Where(c => c.IsActive)
                .Select(c => new SelectListItem { Text = c.Name, Value = c.Id.ToString() }).ToList();
        }

        public async Task<IActionResult> OnPostAcceptAsync(int id, int carrierId)
        {
            try { await _AdminorderAppService.AcceptAsync(id, carrierId); }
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
