using System;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject.Entities
{
    public class WalletTransaction : Entity<int>, IMultiTenant
    {
        public Guid? TenantId { get; set; }
        public int WalletId { get; set; }
        public Wallet Wallet { get; set; }
        public WalletTransactionType Type { get; set; }
        public int Amount { get; set; }        // signed: + credit, - debit
        public int BalanceAfter { get; set; }
        public DateTime Date { get; set; }
        public int? OrderId { get; set; }
        public int? ReturnRequestId { get; set; }
    }
}