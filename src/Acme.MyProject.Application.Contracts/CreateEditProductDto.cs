using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace Acme.MyProject
{
    public class CreateEditProductDto
    {
        [Required]
        public  string? Name { get; set; }
        public string? Description { get; set; }
        [Range(0,100000, ErrorMessage = "price can't be less than 0")]
        public int Price { get; set; }
        [Range(0,1000)]
        public int Quantity { get; set; }
        public List<int>? CategoryIds { get; set; }
        public List<int>? OfferIds { get; set; }

        public byte[]? Picture { get; set; }
        public string? PictureContentType { get; set; }


    }
}
