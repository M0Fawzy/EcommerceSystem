using System;
using System.Collections.Generic;
using System.Text;
using Volo.Abp.Domain.Entities;
using static Acme.MyProject.Entities.Enum;
using Volo.Abp.MultiTenancy;

namespace Acme.MyProject.Entities
{
    public class Order:AggregateRoot<int>, IMultiTenant
    {
        public Guid? TenantId { get; set; }

        public Guid UserId { get; set; }
        public DateTime Date { get; set; }
        public string Name { get; set; }
        public string Address { get; set; }
        public string PhoneNumber { get; set; }
        public string Payment { get; set; }
        public string? MapLink { get; set; }
        public int? CarrierId { get; set; }
        public Carrier? Carrier { get; set; }
        public int? DeliveryAgentId { get; set; }
        public DeliveryAgent? DeliveryAgent { get; set; }
        public DeliveryStatus DeliveryStatus { get; set; }     // None for carrier orders
        public DateTime? AssignedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public int CollectedAmount { get; set; }                // cash the delegate collected
        public string? FailureReason { get; set; }
        public Status OrderStatus { get; set; }
        public int TripFee { get; set; }                    // snapshot of the fee when the trip was made
        public DateTime? TripFeeDate { get; set; }
        public int? TripFeeSettlementId { get; set; }       // set once the fee was paid
        public List<OrderProduct>? OrderProducts { get; set; }
        public enum Status
        {
            Rejected,
            Accepted,
            Pending
        }
    }
}
