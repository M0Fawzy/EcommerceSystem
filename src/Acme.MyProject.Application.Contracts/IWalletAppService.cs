using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Acme.MyProject
{
    public interface IWalletAppService : IApplicationService
    {
        Task<PagedResultDto<WalletTransactionDto>> GetTransactionsAsync(PagedAndSortedResultRequestDto input);
        Task<int> GetBalanceAsync();
    }
}