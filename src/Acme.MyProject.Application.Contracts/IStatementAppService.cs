using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject
{
    public interface IStatementAppService : IApplicationService
    {
        Task<List<StatementPartyDto>> GetPartiesAsync(StatementPartyType type);
        Task<StatementDto> GetStatementAsync(StatementPartyType type, string partyId, DateTime? from, DateTime? to);
    }
}