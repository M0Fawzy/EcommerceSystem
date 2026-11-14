using System;
using System.Collections.Generic;
using Volo.Abp.Application.Dtos;

namespace Acme.MyProject
{
    public class LogsActionDto
    {
        public string? ServiceName { get; set; }
        public string? MethodName { get; set; }
        public DateTime ExecutionTime { get; set; }
        public int ExecutionDuration { get; set; }
        public string? Parameters { get; set; }
    }

    public class LogsDetailsDto : EntityDto<Guid>
    {
        public string? Username { get; set; }
        public DateTime ExecutionTime { get; set; }
        public int ExecutionDuration { get; set; }
        public string? HttpMethod { get; set; }
        public string? Url { get; set; }
        public int? HttpStatusCode { get; set; }
        public string? ClientIpAddress { get; set; }
        public string? BrowserInfo { get; set; }
        public List<LogsActionDto>? Actions { get; set; }
    }
}