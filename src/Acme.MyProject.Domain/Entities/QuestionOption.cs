using System;
using System.Collections.Generic;
using System.Text;
using Volo.Abp.Domain.Entities;

namespace Acme.MyProject.Entities
{
    public class QuestionOption:Entity<int>
    {
        public string OptionText { get; set; }

        public int QuestionId { get; set; }
        public Question Question { get; set; }

        public List<Answer>? Answers { get; set; }

    }
}
