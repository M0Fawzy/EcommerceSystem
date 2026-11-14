using Acme.MyProject.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Uow;

namespace Acme.MyProject.Web.Pages
{
    public class AnswerModel : PageModel
    {
        private readonly IQuestionAppService _questionAppService;
        private readonly IAnswerAppService _answerAppService;
        private readonly IUnitOfWorkManager _unitOfWorkManager;
        public AnswerModel(IQuestionAppService questionAppService, IUnitOfWorkManager unitOfWorkManager, IAnswerAppService answerAppService)
        {
            _questionAppService = questionAppService;
            _unitOfWorkManager = unitOfWorkManager;
            _answerAppService = answerAppService;
        }
        public List<QuestionDto> Questions { get; set; }
        public List<AnswerDto> Answers { get; set; }
        public async Task OnGetAsync(int id)
        {
            Questions=await _answerAppService.GetListAsync(id);
        }
        public async Task <IActionResult> OnPostAddAnswerAsync([FromQuery]int id,List<AnswerSubmission> submissions)
        {
            await _answerAppService.AddAnswer(submissions);
            
            return RedirectToPage(new {id=id});
        }
    }
}
