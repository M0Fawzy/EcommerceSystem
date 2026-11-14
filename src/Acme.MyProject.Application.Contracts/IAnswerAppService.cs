using Acme.MyProject.Entities;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace Acme.MyProject
{
    public interface IAnswerAppService:IApplicationService
    {
        Task<List<AnswerDto>> GetListAsync();
        Task<List<QuestionDto>> GetListAsync(int id);
        Task AddAnswer(List<AnswerSubmission> submissions);
    }
}
