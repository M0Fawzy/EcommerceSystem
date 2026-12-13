using System;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Acme.MyProject.Entities
{
    public class SupplierProduct : Entity<int>, IMultiTenant
    {
        public Guid? TenantId { get; set; }
        public int SupplierId { get; set; }
        public Supplier Supplier { get; set; }
        public int ProductId { get; set; }
        public Product Product { get; set; }
        public int UnitCost { get; set; }       // what the supplier charges, before VAT
    }
}