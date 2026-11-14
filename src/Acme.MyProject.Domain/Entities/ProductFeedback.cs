using System;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Identity;
using Volo.Abp.MultiTenancy;

namespace Acme.MyProject.Entities
{
    public class ProductFeedback : Entity<int>, IMultiTenant
    {
        public Guid? TenantId { get; set; }

        public int ProductId { get; set; }
        public Product Product { get; set; }
        public Guid UserId { get; set; }
        public IdentityUser? User { get; set; }
        public string Text { get; set; }
        public DateTime Date { get; set; }
    }
}