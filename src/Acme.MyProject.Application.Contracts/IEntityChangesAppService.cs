using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Acme.MyProject
{
    public interface IEntityChangesAppService : IApplicationService
    {
        Task<PagedResultDto<EntityChangesDto>> GetListAsync(PagedAndSortedResultRequestDto input);
        Task<EntityChangesDto> GetAsync(Guid id);
    }
}
