using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace Acme.MyProject
{
    public interface IWalletAppService : IApplicationService
    {
        Task<WalletDto> GetAsync();
        Task<int> GetBalanceAsync();
    }
}