using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace Acme.MyProject
{
    public interface ICartAppService:IApplicationService
    {
        Task<List<CartDto>> GetListAsync();
        Task<CartDto> GetAsync(int id);
        Task Checkout(string Name, string Address, string Payment, string MapLink, string PhoneNumber);
        Task DeleteAsync(int id);
        Task MergeGuestCartAsync();
    }
}
