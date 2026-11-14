    using System;
    using System.Collections.Generic;
    using System.Text;
    using Volo.Abp.Domain.Entities;

    namespace Acme.MyProject.Entities
    {
        public class OrderProduct:Entity<int>
        {
            public int OrderId { get; set; }
            public Order Order { get; set; }
            public int ProductId { get; set; }
            public Product Product { get; set; }
            public int price { get; set; }
            public int quantity { get; set; }
        public int? OfferId { get; set; }
        public Offer? Offer { get; set; }
        //public override object[] GetKeys()
        //{
        //    return new object[] { OrderId, ProductId };
        //}
    }
    }
