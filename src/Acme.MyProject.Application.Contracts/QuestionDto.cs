using Acme.MyProject.Entities;
using System;
using System.Collections.Generic;
using System.Text;
using Volo.Abp.Application.Dtos;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject
{
    public class QuestionDto:EntityDto<int>
    {

        public string QuestionText { get; set; }
        public String ProductName { get; set; }
        public List<QuestionOptionDto> Options { get; set; }
        public QuestionType Type { get; set; }
        public List<AnswerDto>? Answers { get; set; }

    }
}
