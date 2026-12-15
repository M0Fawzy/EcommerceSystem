using System;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject.Entities
{
    public class CostLayer : AggregateRoot<int>, IMultiTenant
    {
        public Guid? TenantId { get; set; }
        public int ProductId { get; set; }
        public Product Product { get; set; }
        public int? PurchaseLineId { get; set; }
        public PurchaseLine? PurchaseLine { get; set; }
        public CostLayerSource Source { get; set; }
        public DateTime ReceivedAt { get; set; }
        public int QuantityReceived { get; set; }
        public int QuantityRemaining { get; set; }
        public int UnitCost { get; set; }           // supplier cost + VAT per unit
    }
}