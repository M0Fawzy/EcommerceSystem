using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Acme.MyProject
{
    public interface IPurchaseAppService : IApplicationService
    {
        Task<List<SupplierPriceForPurchaseDto>> GetSupplierPricesAsync(int supplierId);
        Task<int> CreateAsync(CreatePurchaseDto input);
        Task<PagedResultDto<PurchaseDto>> GetListAsync(PagedAndSortedResultRequestDto input);
        Task<PurchaseDetailsDto> GetAsync(int id);
    }
}