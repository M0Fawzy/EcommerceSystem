using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject
{
    public class CreateEditQuestionDto
    {
        [Required]
        public string? QuestionText { get; set; }
        public int ProductId { get; set; }
        public QuestionType Type { get; set; }
        public List<String> Options { get; set; }


    }
}
