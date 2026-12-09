using System;
using System.Collections.Generic;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Identity;
using Volo.Abp.MultiTenancy;

namespace Acme.MyProject.Entities
{
    public class DeliveryAgent : Entity<int>, IMultiTenant
    {
        public Guid? TenantId { get; set; }
        public Guid UserId { get; set; }
        public IdentityUser User { get; set; }
        public string? Vehicle { get; set; }
        public string? PlateNumber { get; set; }
        public bool IsActive { get; set; } = true;
        public List<Order>? Orders { get; set; }
        public List<AgentHandover>? Handovers { get; set; }
    }
}