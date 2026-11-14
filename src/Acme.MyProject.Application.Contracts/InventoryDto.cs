using System;
using System.Collections.Generic;
using System.Text;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;

namespace Acme.MyProject
{
    public class InventoryDto:EntityDto<int>
    {
        public int Stock {  get; set; }
        public int CurrentStock { get; set; }
        public string ProductName { get; set; }
        public int ProductId { get; set; }
        public List<WarehouseQuantityDto> Warehouses { get; set; } = new();
    }
}
