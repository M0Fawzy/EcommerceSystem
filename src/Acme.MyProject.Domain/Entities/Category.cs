using System;
using System.Collections.Generic;
using System.Text;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Acme.MyProject.Entities
{
    public class Category:AggregateRoot<int>, IMultiTenant
    {
        public Guid? TenantId { get; set; }

        public string? Name { get; set; }
        public List<CategoryProduct>? CategoryProducts { get; set; }

        public int? ParentId { get; set; }
        public Category? Parent { get; set; }
        public ICollection<Category> ParentCategories { get; set; } = new List<Category>();
    }
}
