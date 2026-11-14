using System;
using System.Collections.Generic;
using System.Text;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Identity;
using static Volo.Abp.Identity.Settings.IdentitySettingNames;

namespace Acme.MyProject.Entities
{
    public class Answer:Entity<int>
    {

        public Guid UserId { get; set; }
        public IdentityUser User { get; set; }
        public int QuestionId { get; set; }
        public Question Question { get; set; }

        public string? AnswerText { get; set; }        // used when Type == Text
        public int? QuestionOptionId { get; set; }      // used when Type == MCQ
        public QuestionOption? QuestionOption { get; set; }
        public int? RatingValue { get; set; }
    }
}
