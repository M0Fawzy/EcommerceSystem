using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;
using Volo.Abp.Application.Dtos;

namespace Acme.MyProject
{
    public class ProductDto:EntityDto<int>
    {

        public string? Name { get; set; }
        public string? Description { get; set; }
        public int Price { get; set; }
        public byte[]? Picture { get; set; }
        public string? PictureContentType { get; set; }
        public int CurrentStock { get; set; }
        public double AverageRating { get; set; }
        public int RatingCount { get; set; }
        public List<string>? CategoryNames { get; set; }
        public List<int>? CategoryIds { get; set; }
        public List<string>? OfferNames { get; set; }
        public List<int>? OfferIds { get; set; }
        public List<int> ImageIds { get; set; } = new();
    }
}
