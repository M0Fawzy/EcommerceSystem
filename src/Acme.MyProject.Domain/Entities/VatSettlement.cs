using System;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Acme.MyProject.Entities
{
    public class VatSettlement : Entity<int>, IMultiTenant
    {
        public Guid? TenantId { get; set; }
        public int Year { get; set; }
        public int Month { get; set; }
        public int OutputVat { get; set; }
        public int InputVat { get; set; }
        public int CreditBroughtForward { get; set; }
        public int NetPaid { get; set; }                // what was paid to the government
        public int CreditCarriedForward { get; set; }   // when input VAT was larger than output
        public DateTime Date { get; set; }
        public Guid? RecordedByUserId { get; set; }
    }
}