using System;
using System.Collections.Generic;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Acme.MyProject.Entities
{
    public class Supplier : Entity<int>, IMultiTenant
    {
        public Guid? TenantId { get; set; }
        public string Name { get; set; } = "";
        public string? Phone { get; set; }
        public string? Address { get; set; }
        public bool IsActive { get; set; } = true;
        public List<Purchase>? Purchases { get; set; }
        public List<SupplierPayment>? Payments { get; set; }
    }
}