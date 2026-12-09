using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Uow;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject.Web.Pages
{
    [Authorize(Roles = AppRoles.Delegate)]
    public class DeliveriesModel : PageModel
    {
        private readonly IDeliveryAppService _deliveryAppService;
        private readonly IUnitOfWorkManager _unitOfWorkManager;
        public DeliveriesModel(IDeliveryAppService deliveryAppService, IUnitOfWorkManager unitOfWorkManager)
        {
            _deliveryAppService = deliveryAppService;
            _unitOfWorkManager = unitOfWorkManager;
        }

        public int Balance { get; set; }

        public async Task OnGetAsync()
        {
            Balance = await _deliveryAppService.GetMyBalanceAsync();
        }

        public async Task<IActionResult> OnGetDataAsync(bool completed = false, int pagenumber = 1, int pagesize = 10)
        {
            var (page, size) = PagedJson.Normalize(pagenumber, pagesize);
            var result = await _deliveryAppService.GetMyListAsync(new GetDeliveryListDto
            {
                Completed = completed,
                SkipCount = (page - 1) * size,
                MaxResultCount = size
            });
            var items = result.Items.Select(d => new
            {
                orderId = d.OrderId,
                customer = d.CustomerName,
                phone = d.Phone,
                address = d.Address,
                mapLink = d.MapLink,
                payment = d.Payment,
                toCollect = d.AmountToCollect,
                status = d.Status.ToText(),
                statusKey = d.Status.ToString().ToLower(),
                reason = d.FailureReason,
                lines = d.Lines,
                canStart = d.Status == DeliveryStatus.Assigned,
                canFinish = d.Status == DeliveryStatus.Assigned || d.Status == DeliveryStatus.OutForDelivery
            });
            return PagedJson.Create(items, result.TotalCount, page, size);
        }

        public Task<IActionResult> OnPostStartAsync([FromQuery] int id) => RunAsync(() => _deliveryAppService.StartAsync(id));

        public Task<IActionResult> OnPostDeliveredAsync([FromQuery] int id) => RunAsync(() => _deliveryAppService.DeliveredAsync(id));

        public Task<IActionResult> OnPostFailedAsync([FromQuery] int id, string reason)
            => RunAsync(() => _deliveryAppService.FailedAsync(id, reason));

        private async Task<IActionResult> RunAsync(Func<Task> action)
        {
            try
            {
                await action();
                await _unitOfWorkManager.Current.CompleteAsync();
                return new JsonResult(new { success = true });
            }
            catch (UserFriendlyException ex) { return BadRequest(new { message = ex.Message }); }
            catch (EntityNotFoundException) { return BadRequest(new { message = "Order not found" }); }
        }
    }
}