using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace Acme.MyProject
{
    public interface IOfferAppService:IApplicationService
    {
        Task<OfferDto> GetAsync(int id);
        Task<List<OfferDto>> GetListAsync();
        Task<OfferDto> CreateAsync(CreateEditOfferDto input);
        Task UpdateAsync(int id, CreateEditOfferDto input);
        Task DeleteAsync(int id);
    }
}
