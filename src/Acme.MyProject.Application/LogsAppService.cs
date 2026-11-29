using Acme.MyProject.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Polly;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.AuditLogging;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Users;

namespace Acme.MyProject
{
    [Authorize(Roles = "admin")]
    public class LogsAppService : ApplicationService, ILogsAppService
    {
        private readonly IAuditLogRepository _auditLogRepository;
        public LogsAppService(IAuditLogRepository auditLogRepository)
        {
            _auditLogRepository = auditLogRepository;
        }
        public async Task<LogsDto> GetAsync(Guid id)
        {
            var log =await _auditLogRepository.FindAsync(id);
            if (log == null) {
                throw new EntityNotFoundException(typeof(AuditLog),id);
            }
            return ObjectMapper.Map<AuditLog,LogsDto>(log);
        }

        public async Task<PagedResultDto<LogsDto>> GetListAsync(PagedAndSortedResultRequestDto input)
        {
            var total = await _auditLogRepository.GetCountAsync();
            var logs = await _auditLogRepository.GetListAsync(
                sorting: "ExecutionTime desc",
                maxResultCount: input.MaxResultCount,
                skipCount: input.SkipCount,
                includeDetails: false);
            return new PagedResultDto<LogsDto>(total, ObjectMapper.Map<List<AuditLog>, List<LogsDto>>(logs));
        }
        public async Task<LogsDetailsDto> GetDetailsAsync(Guid id)
        {
            var log = await _auditLogRepository.FindAsync(id, includeDetails: true);
            if (log == null)
            {
                throw new EntityNotFoundException(typeof(AuditLog), id);
            }
            return ObjectMapper.Map<AuditLog, LogsDetailsDto>(log);
        }
    }
}
