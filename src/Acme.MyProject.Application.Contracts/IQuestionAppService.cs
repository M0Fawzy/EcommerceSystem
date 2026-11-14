using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace Acme.MyProject
{
    public interface IQuestionAppService:IApplicationService
    {
        Task<List<QuestionDto>> GetListAsync();
        Task<QuestionDto> GetAsync(int id);
        Task <QuestionDto>AddQuestion(CreateEditQuestionDto input);
    }
}
