using System;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject.Entities
{
    public class JournalLine : Entity<int>, IMultiTenant
    {
        public Guid? TenantId { get; set; }
        public int JournalEntryId { get; set; }
        public JournalEntry JournalEntry { get; set; }
        public int AccountId { get; set; }
        public Account Account { get; set; }
        public int Debit { get; set; }              // a line has either a debit or a credit, never both
        public int Credit { get; set; }
        public JournalPartyType PartyType { get; set; }
        public string? PartyKey { get; set; }       // supplier id, delegate id, or client user id (optional detail)
    }
}