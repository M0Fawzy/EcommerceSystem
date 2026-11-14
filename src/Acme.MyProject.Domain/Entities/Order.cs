using System;
using System.Collections.Generic;
using System.Text;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Acme.MyProject.Entities
{
    public class Order:AggregateRoot<int>, IMultiTenant
    {
        public Guid? TenantId { get; set; }

        public Guid UserId { get; set; }
        public DateTime Date { get; set; }
        public string Name { get; set; }
        public string Address { get; set; }
        public string PhoneNumber { get; set; }
        public string Payment { get; set; }
        public string? MapLink { get; set; }
        public int? CarrierId { get; set; }
        public Carrier? Carrier { get; set; }
        public Status OrderStatus { get; set; }
        public List<OrderProduct>? OrderProducts { get; set; }
        public enum Status
        {
            Rejected,
            Accepted,
            Pending
        }
    }
}
