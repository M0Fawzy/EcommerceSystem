using System;
using System.Collections.Generic;
using System.Text;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Acme.MyProject.Entities
{
    public class Offer:AggregateRoot<int>, IMultiTenant
    {
        public Guid? TenantId { get; set; }

        public string? Name { get; set; }
        public string? Description { get; set; }
        public int Price { get; set; }
        public string? PictureContentType { get; set; }
        public byte[]? Picture { get; set; }
        public List<OfferProduct>? OfferProducts { get; set; }
        public List<OrderProduct>? OrderProducts { get; set; }
        public List<Cart>? Carts { get; set; }



    }
}
