using System;
using System.Collections.Generic;
using Volo.Abp.Application.Dtos;

namespace Acme.MyProject
{
    public class PurchaseItemDto
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
        public int UnitCost { get; set; }               // typed by the admin: what the supplier agreed, WITH VAT
    }

    public class CreatePurchaseDto
    {
        public int SupplierId { get; set; }
        public int WarehouseId { get; set; }
        public int DownPaymentPercent { get; set; }     // 0..100
        public List<PurchaseItemDto> Items { get; set; } = new();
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

    public class SupplierPurchaseLineDto
    {
        public string ProductName { get; set; } = "";
        public int Quantity { get; set; }
        public int UnitCost { get; set; }
        public int Vat { get; set; }
        public int LineTotal { get; set; }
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