using System;
using System.Collections.Generic;
using Volo.Abp.Application.Dtos;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject
{
    public class SupplierDto : EntityDto<int>
    {
        public Guid UserId { get; set; }
        public string? UserName { get; set; }
        public string? Name { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public bool IsActive { get; set; }
        public int Debt { get; set; }               // what we still owe the supplier
    }

    public class CreateSupplierDto
    {
        public string? UserName { get; set; }
        public string? Name { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? Password { get; set; }
    }

    public class UpdateSupplierDto
    {
        public string? Name { get; set; }
        public string? Phone { get; set; }
        public bool IsActive { get; set; }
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