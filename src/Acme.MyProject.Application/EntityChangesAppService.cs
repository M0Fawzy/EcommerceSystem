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
    public class EntityChangesAppService : ApplicationService, IEntityChangesAppService
    {
        private readonly IAuditLogRepository _auditLogRepository;
        public EntityChangesAppService(IAuditLogRepository auditLogRepository)
        {
            _auditLogRepository = auditLogRepository;
        }
        public async Task<EntityChangesDto> GetAsync(Guid id)
        {
            var log = await _auditLogRepository.GetEntityChange(id);
            if (log == null)
            {
                throw new EntityNotFoundException(typeof(EntityChange), id);
            }
            return ObjectMapper.Map<EntityChange, EntityChangesDto>(log);
        }

        public async Task<PagedResultDto<EntityChangesDto>> GetListAsync(PagedAndSortedResultRequestDto input)
        {
            var total = await _auditLogRepository.GetEntityChangeCountAsync();
            var logs = await _auditLogRepository.GetEntityChangeListAsync(
                sorting: "ChangeTime desc",
                maxResultCount: input.MaxResultCount,
                skipCount: input.SkipCount,
                includeDetails: false);
            return new PagedResultDto<EntityChangesDto>(total, ObjectMapper.Map<List<EntityChange>, List<EntityChangesDto>>(logs));
        }
    }
}
