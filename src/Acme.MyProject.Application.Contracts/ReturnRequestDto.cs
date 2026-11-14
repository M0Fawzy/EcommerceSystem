using System;
using System.Collections.Generic;
using System.Text;
using Volo.Abp.Application.Dtos;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject
{
    public class ReturnRequestDto : EntityDto<int>
    {
        public int OrderId { get; set; }
        public ReturnStatus Status { get; set; }
        public DateTime Date { get; set; }
        public string? CustomerName { get; set; }
        public ReturnReason Reason { get; set; }
        public string? Note { get; set; }
        public string? CarrierName { get; set; }
        public List<string> Lines { get; set; } = new();
    }
}
