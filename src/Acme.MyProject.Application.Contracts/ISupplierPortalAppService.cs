using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Acme.MyProject
{
    public interface ISupplierPortalAppService : IApplicationService
    {
        Task<PagedResultDto<SupplierPriceDto>> GetMyPricesAsync(GetSupplierPriceListDto input);
        Task SetPriceAsync(int productId, int unitCost);
        Task RemovePriceAsync(int productId);
        Task<PagedResultDto<SupplierPurchaseDto>> GetMyPurchasesAsync(PagedAndSortedResultRequestDto input);
        Task<int> GetMyDebtAsync();
    }
}