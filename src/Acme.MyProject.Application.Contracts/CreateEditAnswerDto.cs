using System;
using System.Collections.Generic;
using System.Text;

namespace Acme.MyProject
{
    public class CreateEditAnswerDto
    {
        public int QuestionId { get; set; }

        public string? AnswerText { get; set; }        // used when Type == Text
        public int? QuestionOptionId { get; set; }      // used when Type == MCQ
        public int? RatingValue { get; set; }

    }
}
