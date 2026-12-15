using System;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Acme.MyProject.Entities
{
    public class CostConsumption : Entity<int>, IMultiTenant
    {
        public Guid? TenantId { get; set; }
        public int CostLayerId { get; set; }
        public CostLayer CostLayer { get; set; }
        public int ProductId { get; set; }
        public int? OrderId { get; set; }           // null = written off (stocktake loss)
        public int Quantity { get; set; }
        public int UnitCost { get; set; }           // copied from the layer
        public DateTime Date { get; set; }
        public bool Reversed { get; set; }          // true once a return or failed delivery put it back
    }
}