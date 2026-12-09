using System;
using System.Collections.Generic;
using Volo.Abp.Application.Dtos;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject
{
    public class DeliveryAgentDto : EntityDto<int>
    {
        public Guid UserId { get; set; }
        public string? UserName { get; set; }
        public string? Name { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? Vehicle { get; set; }
        public string? PlateNumber { get; set; }
        public bool IsActive { get; set; }
        public int CashBalance { get; set; }
    }

    public class CreateDeliveryAgentDto
    {
        public string? UserName { get; set; }
        public string? Name { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? Password { get; set; }
        public string? Vehicle { get; set; }
        public string? PlateNumber { get; set; }
    }

    public class UpdateDeliveryAgentDto
    {
        public string? Name { get; set; }
        public string? Phone { get; set; }
        public string? Vehicle { get; set; }
        public string? PlateNumber { get; set; }
        public bool IsActive { get; set; }
    }

    public class AgentHandoverDto
    {
        public DateTime Date { get; set; }
        public int Amount { get; set; }
        public string? Note { get; set; }
    }

    public class GetDeliveryListDto : PagedAndSortedResultRequestDto
    {
        public bool Completed { get; set; }
    }

    public class DeliveryDto
    {
        public int OrderId { get; set; }
        public DateTime? AssignedAt { get; set; }
        public string? CustomerName { get; set; }
        public string? Phone { get; set; }
        public string? Address { get; set; }
        public string? MapLink { get; set; }
        public string? Payment { get; set; }
        public DeliveryStatus Status { get; set; }
        public int AmountToCollect { get; set; }
        public string? FailureReason { get; set; }
        public List<string> Lines { get; set; } = new();
    }
}