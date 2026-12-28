using System;
using Volo.Abp.Application.Dtos;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject
{
    public class SupplierDto : EntityDto<int>
    {
        public string Name { get; set; } = "";
        public string? Phone { get; set; }
        public string? Address { get; set; }
        public bool IsActive { get; set; }
        public int Debt { get; set; }               // what we still owe the supplier
    }

    public class CreateEditSupplierDto
    {
        public string? Name { get; set; }
        public string? Phone { get; set; }
        public string? Address { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class SupplierPaymentDto
    {
        public DateTime Date { get; set; }
        public SupplierPaymentType Type { get; set; }
        public int Amount { get; set; }
        public int? PurchaseId { get; set; }
        public string? Note { get; set; }
    }
}