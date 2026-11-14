using System;
using System.Collections.Generic;
using System.Text;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Acme.MyProject.Entities
{
    public class Inventory:AggregateRoot<int>, IMultiTenant
    {
        public Guid? TenantId { get; set; }

        public int Stock {  get; set; }
        public int CurrentStock { get; set; }
        public int ProductId { get; set; }
        public Product Product { get; set; }
    }
}
