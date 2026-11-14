using System;
using System.Collections.Generic;
using System.Text;
using Volo.Abp.Domain.Entities;

namespace Acme.MyProject.Entities
{
    public class CategoryProduct:Entity
    {
        public int CategoryId { get; set; }
        public Category Category { get; set; }
        public int ProductId { get; set; }
        public Product Product { get; set; }
        public override object[] GetKeys()
        {
            return new object[] { CategoryId, ProductId };
        }
    }
}
