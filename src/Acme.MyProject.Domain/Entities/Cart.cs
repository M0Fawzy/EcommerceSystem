using System;
using System.Collections.Generic;
using System.Text;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Acme.MyProject.Entities
{
    public class Cart:AggregateRoot<int>, IMultiTenant
    {
        public Guid? TenantId { get; set; }

        public Guid UserId { get; set; }
        public int ProductId { get; set; }
        public Product Product { get; set; }
        public int Quantity { get; set; }
        public int? OfferId { get; set; }
        public Offer? Offer { get; set; }
        //public override object[] GetKeys()
        //{
        //    return new object[] { UserId, ProductId };
        //}
    }
}
