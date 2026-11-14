using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace Acme.MyProject
{
    public interface IEntityChangesAppService : IApplicationService
    {
        Task<List<EntityChangesDto>> GetListAsync();
        Task<EntityChangesDto> GetAsync(Guid id);
    }
}
