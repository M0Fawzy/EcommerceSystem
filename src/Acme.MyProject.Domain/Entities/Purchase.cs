using System;
using System.Collections.Generic;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Acme.MyProject.Entities
{
    public class Purchase : Entity<int>, IMultiTenant
    {
        public Guid? TenantId { get; set; }
        public int SupplierId { get; set; }
        public Supplier Supplier { get; set; }
        public int WarehouseId { get; set; }
        public Warehouse Warehouse { get; set; }
        public DateTime Date { get; set; }
        public int Subtotal { get; set; }               // sum of unit cost x quantity
        public int VatAmount { get; set; }
        public int Total { get; set; }                  // Subtotal + VatAmount
        public int DownPaymentPercent { get; set; }     // 0..100, chosen per purchase
        public int DownPaymentAmount { get; set; }      // what was actually paid now
        public List<PurchaseLine>? Lines { get; set; }
        public List<SupplierPayment>? Payments { get; set; }
    }
}