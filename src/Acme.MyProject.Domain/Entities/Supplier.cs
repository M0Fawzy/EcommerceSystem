using System;
using System.Collections.Generic;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Identity;
using Volo.Abp.MultiTenancy;

namespace Acme.MyProject.Entities
{
    public class Supplier : Entity<int>, IMultiTenant
    {
        public Guid? TenantId { get; set; }
        public Guid UserId { get; set; }
        public IdentityUser User { get; set; }
        public bool IsActive { get; set; } = true;
        public List<SupplierProduct>? Products { get; set; }
        public List<Purchase>? Purchases { get; set; }
        public List<SupplierPayment>? Payments { get; set; }
    }
}