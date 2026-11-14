using System;
using System.Collections.Generic;
using System.Text;
using Volo.Abp.Application.Dtos;

namespace Acme.MyProject
{
    public class CategoryDto:EntityDto<int>
    {
        public string? Name { get; set; }
        public string? ParentName { get; set; }
        public int? ParentId { get; set; }


    }
}
