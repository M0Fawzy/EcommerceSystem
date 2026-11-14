using System;
using System.Collections.Generic;
using System.Text;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject.Entities
{
    public class Question:AggregateRoot<int>, IMultiTenant
    {
        public Guid? TenantId { get; set; }

        public string QuestionText { get; set; }
        public QuestionType Type { get; set; }

        public int ProductId { get; set; }
        public Product? Product { get; set; }

        public List<QuestionOption>? Options { get; set; }  // only used when Type == MCQ
        public List<Answer>? Answers { get; set; }

    }
}
