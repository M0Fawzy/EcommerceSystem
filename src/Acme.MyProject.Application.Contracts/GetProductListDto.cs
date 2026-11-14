using System;
using System.Collections.Generic;
using System.Text;
using Volo.Abp.Application.Dtos;

namespace Acme.MyProject
{
    public class GetProductListDto : PagedAndSortedResultRequestDto
    {
        public string? SearchString { get; set; }
        public int? FilterString { get; set; }
    }
}
