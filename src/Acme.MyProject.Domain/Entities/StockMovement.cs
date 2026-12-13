using System;
using System.Collections.Generic;
using System.Text;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Identity;
using Volo.Abp.MultiTenancy;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject.Entities
{
    public class StockMovement: Entity<int>, IMultiTenant
    {
        public Guid? TenantId { get; set; }
        public int? PurchaseId { get; set; }
        public int ProductId { get; set; }
        public Product Product { get; set; }
        public StockMovementType Type { get; set; }
        public IdentityUser User { get; set; }
        public Guid? UserId { get; set; }
        public int? WarehouseId { get; set; }
        public Warehouse? Warehouse { get; set; }
        public int Quantity { get; set; }
        public int? OrderId { get; set; }
        public DateTime Date { get; set; }
    }
}
