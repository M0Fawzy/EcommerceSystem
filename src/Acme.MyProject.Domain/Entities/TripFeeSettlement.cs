using System;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject.Entities
{
    public class TripFeeSettlement : Entity<int>, IMultiTenant
    {
        public Guid? TenantId { get; set; }
        public TripPartyType PartyType { get; set; }
        public int? DeliveryAgentId { get; set; }
        public DeliveryAgent? DeliveryAgent { get; set; }
        public int? CarrierId { get; set; }
        public Carrier? Carrier { get; set; }
        public int Year { get; set; }
        public int Month { get; set; }
        public int TripCount { get; set; }
        public int Amount { get; set; }
        public DateTime Date { get; set; }
        public Guid? RecordedByUserId { get; set; }
    }
}