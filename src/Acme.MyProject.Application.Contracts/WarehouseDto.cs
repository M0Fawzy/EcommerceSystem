using System;
using System.Collections.Generic;
using System.Text;
using Volo.Abp.Application.Dtos;

namespace Acme.MyProject
{
    public class WarehouseDto : EntityDto<int>
    {
        public string Name { get; set; }
        public int TotalStock { get; set; }
    }

    public class WarehouseProductStockDto
    {
        public string ProductName { get; set; }
        public int Quantity { get; set; }
    }

    public class WarehouseQuantityDto
    {
        public int WarehouseId { get; set; }
        public string WarehouseName { get; set; }
        public int Quantity { get; set; }
    }
}
