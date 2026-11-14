using System;
using System.Collections.Generic;
using System.Text;
using Volo.Abp.Auditing;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Acme.MyProject.Entities
{
    public class ProductImage:Entity<int>, IMultiTenant
    {
        public Guid? TenantId { get; set; }

        public int ProductId { get; set; }
        [DisableAuditing]
        public byte[]? Picture { get; set; }
        public string? PictureContentType { get; set; }
        public Product Product { get; set; }
        public int SortOrder { get; set; }
    }
}
