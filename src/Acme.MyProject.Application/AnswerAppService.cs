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
using Enum = Acme.MyProject.Entities.Enum;

namespace Acme.MyProject
{
    [Authorize]
    public class AnswerAppService : ApplicationService, IAnswerAppService
    {
        private readonly IRepository<Question, int> _questionRepository;
        private readonly IRepository<Answer,int> _answerRepository;
        public AnswerAppService(IRepository<Question, int> questionRepository, IRepository<Answer,int> answerRepository)
        {
            _questionRepository = questionRepository;
            _answerRepository= answerRepository;
        }
        
        public async Task AddAnswer(List<AnswerSubmission> submissions)
        {
            var uid = CurrentUser.Id;
            
            var queryable = await _questionRepository.GetQueryableAsync();
            
            foreach (var s in submissions)
            { 
                var question= await queryable.Include(o => o.Options).FirstOrDefaultAsync(p => p.Id == s.QuestionId);
                if (question == null)
                {
                    throw new EntityNotFoundException(typeof(Question));
                }
                var answer = new Answer { UserId = (Guid)uid, QuestionId = s.QuestionId };
                
                
                if (question.Type == Enum.QuestionType.Text && string.IsNullOrWhiteSpace(s.AnswerText))
                {
                    continue;  // user left this one blank — skip it, not an error
                }
                if (question.Type == Enum.QuestionType.MCQ && s.QuestionOptionId == null)
                {
                    continue;
                }
                if (question.Type == Enum.QuestionType.Rating && s.RatingValue == null)
                {
                    continue;
                }
                if (question.Type == Enum.QuestionType.MCQ)
                {
                    if (s.QuestionOptionId == null || !question.Options.Any(o => o.Id == s.QuestionOptionId))
                        throw new UserFriendlyException("option is not valid");
                    answer.QuestionOptionId = s.QuestionOptionId;
                }
                else if (question.Type == Enum.QuestionType.Rating)
                {
                    if (s.RatingValue == null || s.RatingValue < 1 || s.RatingValue > 5)
                        throw new UserFriendlyException("Rating Value Should be between 1 and 5");
                    answer.RatingValue = s.RatingValue;
                }
                else if (question.Type == Enum.QuestionType.Text)
                {
                    if (string.IsNullOrWhiteSpace(s.AnswerText))
                        throw new UserFriendlyException("The String Must not Be Empty");
                    answer.AnswerText = s.AnswerText;
                }
                await _answerRepository.InsertAsync(answer,autoSave:true);
            }
            
        }

        public async Task<List<QuestionDto>> GetListAsync(int id)
        {
            var queryable = await _questionRepository.GetQueryableAsync();
            var question = await queryable.Where(p => p.ProductId == id).Include(o => o.Options).ToListAsync();
            
            return ObjectMapper.Map<List<Question>,List<QuestionDto>>(question);
        }

        public async Task<List<AnswerDto>> GetListAsync()
        {
            var queryable=await _answerRepository.GetQueryableAsync();
            var answers=await queryable.ToListAsync();
            return ObjectMapper.Map<List<Answer>,List<AnswerDto>>(answers);
        }
    }
}
