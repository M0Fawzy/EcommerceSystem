using System;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject.Entities
{
    public class SupplierPayment : Entity<int>, IMultiTenant
    {
        public Guid? TenantId { get; set; }
        public int SupplierId { get; set; }
        public Supplier Supplier { get; set; }
        public int? PurchaseId { get; set; }            // set for a down payment, null for a general debt payment
        public Purchase? Purchase { get; set; }
        public SupplierPaymentType Type { get; set; }
        public int Amount { get; set; }                 // always positive
        public DateTime Date { get; set; }
        public Guid? RecordedByUserId { get; set; }
        public string? Note { get; set; }
    }
}