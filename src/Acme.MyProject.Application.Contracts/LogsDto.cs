using System;
using System.Collections.Generic;
using System.Text;
using Volo.Abp.Application.Dtos;

namespace Acme.MyProject
{
    public class LogsDto:EntityDto<Guid>
    {
        public String? Username { get; set; }
        public DateTime ExecutionTime { get; set; }
        public String? HttpMethod { get; set; }
        public string? Url { get; set; }
        public int? HttpStatusCode { get; set; }

    }
}
