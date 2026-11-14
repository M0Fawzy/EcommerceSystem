using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace Acme.MyProject
{
    public interface ILogsAppService:IApplicationService
    {
        Task<List<LogsDto>> GetListAsync();
        Task<LogsDto> GetAsync(Guid id);
        Task<LogsDetailsDto> GetDetailsAsync(Guid id);
    }
}
