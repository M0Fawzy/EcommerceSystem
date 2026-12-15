using System;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject.Entities
{
    public class FinanceEntry : Entity<int>, IMultiTenant
    {
        public Guid? TenantId { get; set; }
        public DateTime Date { get; set; }
        public CashDirection Direction { get; set; }
        public FinanceCategory Category { get; set; }
        public int Amount { get; set; }                 // always positive; Direction says the sign
        public string? Description { get; set; }
        public int? SourceId { get; set; }              // the payment, handover or order this came from
        public Guid? RecordedByUserId { get; set; }
    }
}