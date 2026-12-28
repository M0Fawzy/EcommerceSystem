using System;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject.Entities
{
    public class Account : Entity<int>, IMultiTenant
    {
        public Guid? TenantId { get; set; }
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";
        public AccountType Type { get; set; }
        public bool IsActive { get; set; } = true;
    }
}