using System;
using System.Collections.Generic;
using System.Text;

namespace Acme.MyProject
{
    public class CreateEditOfferDto
    {
        public string? Name { get; set; }
        public string? Description { get; set; }
        public int Price { get; set; }
        public byte[]? Picture { get; set; }
        public string? PictureContentType { get; set; }
    }
}
