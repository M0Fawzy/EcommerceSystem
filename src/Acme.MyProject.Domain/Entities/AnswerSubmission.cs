using System;
using System.Collections.Generic;
using System.Text;

namespace Acme.MyProject.Entities
{
    public class AnswerSubmission
    {
        public int QuestionId { get; set; }
        public string? AnswerText { get; set; }
        public int? QuestionOptionId { get; set; }
        public int? RatingValue { get; set; }
    }
}
