using System;
using System.Collections.Generic;
using System.Text;
using Volo.Abp.Application.Dtos;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject
{
    public class StockMovementDto:EntityDto<int>
    {
        public string? ProductName { get; set; }
        public StockMovementType Type { get; set; }
        public string? UserName { get; set; }
        public int Quantity { get; set; }
        public int? OrderId { get; set; }
        public string? WarehouseName { get; set; }
        public DateTime Date { get; set; }
        public int? PurchaseId { get; set; }
    }
}
