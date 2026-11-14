using System;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject.Entities
{
    public class ReturnRequest : Entity<int>, IMultiTenant
    {
        public Guid? TenantId { get; set; }

        public int OrderId { get; set; }
        public Order Order { get; set; }
        public Guid UserId { get; set; }
        public ReturnStatus Status { get; set; }
        public DateTime Date { get; set; }
        public ReturnReason Reason { get; set; }
        public int? CarrierId { get; set; }
        public Carrier? Carrier { get; set; }
        public string? Note { get; set; }
    }
}