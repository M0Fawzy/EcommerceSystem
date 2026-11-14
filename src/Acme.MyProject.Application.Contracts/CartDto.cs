using System;
using System.Collections.Generic;
using System.Text;
using Volo.Abp.Application.Dtos;

namespace Acme.MyProject
{
    public class CartDto
    {
        public int Id { get; set; }
        public int Quantity { get; set; }
        public string ProductName { get; set; }
        public int ProductPrice { get; set; }
        public int ProductId { get; set; }
        public int? OfferId { get; set; }
        public string? OfferName { get; set; }
        public int? OfferPrice { get; set; }
        public int LineTotal { get; set; }


    }
}
