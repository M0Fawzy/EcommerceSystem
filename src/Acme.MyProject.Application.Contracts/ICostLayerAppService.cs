using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace Acme.MyProject
{
    public interface ICostLayerAppService : IApplicationService
    {
        Task<OpeningCostsResultDto> CreateOpeningLayersAsync();       // returns how many products got a layer
        Task<List<CostLayerDto>> GetLayersAsync(int productId);
    }
}