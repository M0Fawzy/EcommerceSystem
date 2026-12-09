using System;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Acme.MyProject.Entities
{
    public class AgentHandover : Entity<int>, IMultiTenant
    {
        public Guid? TenantId { get; set; }
        public int DeliveryAgentId { get; set; }
        public DeliveryAgent DeliveryAgent { get; set; }
        public int Amount { get; set; }
        public DateTime Date { get; set; }
        public Guid? RecordedByUserId { get; set; }
        public string? Note { get; set; }
    }
}