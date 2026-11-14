using System;
using System.Collections.Generic;
using System.Text;
using Volo.Abp.Domain.Entities;
namespace Acme.MyProject.Entities
{
    public class WarehouseStock : Entity
    {
        public int WarehouseId { get; set; }
        public Warehouse Warehouse { get; set; }
        public int ProductId { get; set; }
        public Product Product { get; set; }
        public int Quantity { get; set; }

        public override object[] GetKeys()
        {
            return new object[] { WarehouseId, ProductId };
        }
    }
}
