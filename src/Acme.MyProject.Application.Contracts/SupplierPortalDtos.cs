using System;
using System.Collections.Generic;
using Volo.Abp.Application.Dtos;

namespace Acme.MyProject
{
    public class GetSupplierPriceListDto : PagedAndSortedResultRequestDto
    {
        public string? SearchString { get; set; }
    }

    public class SupplierPriceDto
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = "";
        public int? UnitCost { get; set; }          // null = this supplier has not priced it yet
    }

    public class SupplierPurchaseLineDto
    {
        public string ProductName { get; set; } = "";
        public int Quantity { get; set; }
        public int UnitCost { get; set; }
        public int Vat { get; set; }
        public int LineTotal { get; set; }
    }

    public class SupplierPurchaseDto
    {
        public int Id { get; set; }                 // receipt number
        public DateTime Date { get; set; }
        public int Subtotal { get; set; }
        public int VatAmount { get; set; }
        public int Total { get; set; }
        public int DownPaymentPercent { get; set; }
        public int DownPaymentAmount { get; set; }
        public List<SupplierPurchaseLineDto> Lines { get; set; } = new();
    }
}