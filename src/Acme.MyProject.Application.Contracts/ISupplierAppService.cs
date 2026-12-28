using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace Acme.MyProject
{
    public interface ISupplierAppService : IApplicationService
    {
        Task<List<SupplierDto>> GetListAsync();
        Task CreateAsync(CreateEditSupplierDto input);
        Task UpdateAsync(int id, CreateEditSupplierDto input);
        Task DeleteAsync(int id);
        Task PayDebtAsync(int id, int amount, string? note);
        Task<List<SupplierPaymentDto>> GetPaymentsAsync(int id);
    }
}