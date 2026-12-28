using System;
using System.Collections.Generic;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject.Entities
{
    public class JournalEntry : Entity<int>, IMultiTenant
    {
        public Guid? TenantId { get; set; }
        public DateTime Date { get; set; }
        public string Description { get; set; } = "";
        public JournalSource Source { get; set; }
        public int? SourceId { get; set; }          // the purchase, order, payment... this entry came from
        public JournalKind Kind { get; set; }
        public Guid? RecordedByUserId { get; set; }
        public List<JournalLine> Lines { get; set; } = new();
    }
}