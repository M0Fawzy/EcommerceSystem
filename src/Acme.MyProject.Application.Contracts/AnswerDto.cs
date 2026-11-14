using System;
using System.Collections.Generic;
using System.Text;
using Volo.Abp.Application.Dtos;

namespace Acme.MyProject
{
    public class AnswerDto:EntityDto<int>
    {
        public string? AnswerText { get; set; }        // used when Type == Text
        public String? QuestionOptionText { get; set; }      // used when Type == MCQ
        public int? RatingValue { get; set; }
        public string? UserName { get; set; }
    }
}
