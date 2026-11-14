using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using static Acme.MyProject.Entities.Enum;
using Volo.Abp.Application.Services;

namespace Acme.MyProject
{
    public interface IReturnRequestAppService : IApplicationService
    {
        Task RequestAsync(int orderId, ReturnReason reason, string? note);
        Task<List<ReturnRequestDto>> GetMyListAsync();
        Task<List<ReturnRequestDto>> GetListAsync();
        Task AcceptAsync(int id, int carrierId);
        Task RejectAsync(int id);
    }
}
