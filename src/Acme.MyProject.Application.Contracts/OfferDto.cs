using System;
using System.Collections.Generic;
using System.Text;
using Volo.Abp.Application.Dtos;

namespace Acme.MyProject
{
    public class OfferDto:EntityDto<int>
    {
        public string? Name { get; set; }
        public string? Description { get; set; }
        public int Price { get; set; }
        public byte[]? Picture { get; set; }
        public string? PictureContentType { get; set; }
        public List<String> ProductNames { get; set; } = new();
    }
}
