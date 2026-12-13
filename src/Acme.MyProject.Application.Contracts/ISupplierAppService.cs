using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace Acme.MyProject
{
    public interface ISupplierAppService : IApplicationService
    {
        Task<List<SupplierDto>> GetListAsync();
        Task CreateAsync(CreateSupplierDto input);
        Task UpdateAsync(int id, UpdateSupplierDto input);
        Task PayDebtAsync(int id, int amount, string? note);
        Task<List<SupplierPaymentDto>> GetPaymentsAsync(int id);
    }
}