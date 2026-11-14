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
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Users;
using Volo.Abp.AuditLogging;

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

        public async Task<List<EntityChangesDto>> GetListAsync()
        {
            var logs = await _auditLogRepository.GetEntityChangeListAsync(
    sorting: "ChangeTime desc",
    maxResultCount: 100,
    includeDetails: true);

            return ObjectMapper.Map<List<EntityChange>, List<EntityChangesDto>>(logs);
        }
    }
}
