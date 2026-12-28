using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace Acme.MyProject
{
    public interface ILedgerSetupAppService : IApplicationService
    {
        Task<OpeningProposalDto> GetProposalAsync();
        Task PostOpeningAsync(PostOpeningDto input);
        Task<List<TieOutRowDto>> GetTieOutAsync();
    }
}