using System;
using System.Collections.Generic;
using System.Text;
using Volo.Abp.Domain.Entities;

namespace Acme.MyProject.Entities
{
    public class OfferProduct : Entity
    {
        public int OfferId { get; set; }
        public Offer Offer { get; set; }
        public int ProductId { get; set; }
        public Product Product { get; set; }
        public override object[] GetKeys()
        {
            return new object[] { OfferId, ProductId };
        }
    }
}
