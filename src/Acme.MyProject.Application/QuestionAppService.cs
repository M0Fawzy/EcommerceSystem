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

namespace Acme.MyProject
{
    public class QuestionAppService : ApplicationService, IQuestionAppService
    {
        private readonly IRepository<Question, int> _questionRepository;
        private readonly IRepository<QuestionOption> _questionoptionRepository;
        public QuestionAppService(IRepository<Question, int> questionRepository, IRepository<QuestionOption> questionoptionRepository)
        {
            _questionRepository = questionRepository;
            _questionoptionRepository = questionoptionRepository;
        }
        public async Task<QuestionDto> AddQuestion(CreateEditQuestionDto input)
        {
            var queryable = await _questionRepository.GetQueryableAsync();
            var question = ObjectMapper.Map<CreateEditQuestionDto, Question>(input);
                        await _questionRepository.InsertAsync(question,autoSave:true);
            
            foreach (var item in input.Options) {
                if (!string.IsNullOrWhiteSpace(item))
                {
                   await _questionoptionRepository.InsertAsync(new QuestionOption() { QuestionId = question.Id, OptionText = item },autoSave:true);
                }
            }
            var createdQuestion = await queryable
        .Include(p => p.Product)
        .FirstAsync(q => q.Id == question.Id);

            return ObjectMapper.Map<Question, QuestionDto>(createdQuestion);
        }

        public async Task<QuestionDto> GetAsync(int id)
        {
            var queryable = await _questionRepository.GetQueryableAsync();
            var question = await queryable.Include(p => p.Product).Include(a => a.Answers).ThenInclude(o => o.QuestionOption).FirstOrDefaultAsync(i => i.Id == id);
            if (question == null) {
                throw new EntityNotFoundException(typeof(Question), id);
            }
            return ObjectMapper.Map<Question, QuestionDto>(question);
        }

        public async Task<List<QuestionDto>> GetListAsync()
        {
            var queryable = await _questionRepository.GetQueryableAsync();
            var questions = await queryable.Include(p => p.Product).Include(a => a.Answers).ThenInclude(o => o.QuestionOption).Include(a => a.Answers).ThenInclude(u => u.User).ToListAsync();
            return ObjectMapper.Map<List<Question>, List<QuestionDto>>(questions);
        }
    }
}
