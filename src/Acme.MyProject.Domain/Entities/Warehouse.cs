using System;
using System.Collections.Generic;
using System.Text;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Acme.MyProject.Entities
{
    public class Warehouse : Entity<int>, IMultiTenant
    {
        public Guid? TenantId { get; set; }

        public string Name { get; set; }
        public List<WarehouseStock>? Stocks { get; set; }
    }
}
