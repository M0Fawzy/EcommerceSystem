using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace Acme.MyProject
{
    public interface ICarrierAppService : IApplicationService
    {
        Task<List<CarrierDto>> GetListAsync();
        Task CreateAsync(CreateEditCarrierDto input);
        Task UpdateAsync(int id, CreateEditCarrierDto input);
        Task DeleteAsync(int id);
    }
}