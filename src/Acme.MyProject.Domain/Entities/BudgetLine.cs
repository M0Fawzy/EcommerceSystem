using System;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Acme.MyProject.Entities
{
    public class BudgetLine : Entity<int>, IMultiTenant
    {
        public Guid? TenantId { get; set; }
        public int Year { get; set; }
        public int Month { get; set; }
        public int AccountId { get; set; }
        public Account Account { get; set; }
        public int Amount { get; set; }         // planned amount, without VAT; always positive
    }
}