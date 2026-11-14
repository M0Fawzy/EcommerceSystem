using System;
using System.Collections.Generic;
using System.Text;

namespace Acme.MyProject
{
    public class OrderProductDto
    {
        public int Price { get; set; }
        public int Quantity { get; set; }
        public string ProductName { get; set; }
        public string? OfferName { get; set; }
    }
}
