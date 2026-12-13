using System;
using System.Collections.Generic;
using Volo.Abp.Application.Dtos;

namespace Acme.MyProject
{
    public class PurchaseItemDto
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
        public int ExpectedUnitCost { get; set; }       // the cost the admin saw on screen
    }

    public class CreatePurchaseDto
    {
        public int SupplierId { get; set; }
        public int WarehouseId { get; set; }
        public int DownPaymentPercent { get; set; }     // 0..100
        public List<PurchaseItemDto> Items { get; set; } = new();
    }

    public class SupplierPriceForPurchaseDto
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = "";
        public int UnitCost { get; set; }
    }

    public class PurchaseDto : EntityDto<int>
    {
        public DateTime Date { get; set; }
        public string? SupplierName { get; set; }
        public string? WarehouseName { get; set; }
        public int Subtotal { get; set; }
        public int VatAmount { get; set; }
        public int Total { get; set; }
        public int DownPaymentPercent { get; set; }
        public int DownPaymentAmount { get; set; }
    }
    public class PurchaseDetailsDto : EntityDto<int>
    {
        public DateTime Date { get; set; }
        public string? SupplierName { get; set; }
        public string? WarehouseName { get; set; }
        public int Subtotal { get; set; }
        public int VatAmount { get; set; }
        public int Total { get; set; }
        public int DownPaymentPercent { get; set; }
        public int DownPaymentAmount { get; set; }
        public List<SupplierPurchaseLineDto> Lines { get; set; } = new();
    }
}