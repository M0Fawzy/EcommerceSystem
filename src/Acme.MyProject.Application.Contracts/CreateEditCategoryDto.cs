using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace Acme.MyProject
{
    public class CreateEditCategoryDto
    {
        [Required]
        public string? Name { get; set; }
        public int? ParentId { get; set; }

    }
}
