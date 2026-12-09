using Acme.MyProject.Entities;
using System;
using System.Collections.Generic;
using System.Text;
using Volo.Abp.Application.Dtos;
using static Acme.MyProject.Entities.Enum;
using static Acme.MyProject.Entities.Order;

namespace Acme.MyProject
{
    public class OrderDto:EntityDto<int>
    {
        public DateTime Date { get; set; }
        public string Name { get; set; }
        public string Address { get; set; }
        public string PhoneNumber { get; set; }
        public string Payment { get; set; }
        public string? MapLink { get; set; }
        public string? OfferName { get; set; }
        public Status OrderStatus { get; set; }
        public string? CarrierName { get; set; }
        public string? CarrierPhone { get; set; }
        public int? DeliveryAgentId { get; set; }
        public string? DeliveryAgentName { get; set; }
        public string? DeliveryAgentPhone { get; set; }
        public DeliveryStatus DeliveryStatus { get; set; }
        public List<OrderProductDto>? ProductInfo { get; set; }

    }
}
