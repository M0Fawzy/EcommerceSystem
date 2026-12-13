using Volo.Abp.Domain.Entities;

namespace Acme.MyProject.Entities
{
    public class PurchaseLine : Entity<int>
    {
        public int PurchaseId { get; set; }
        public Purchase Purchase { get; set; }
        public int ProductId { get; set; }
        public Product Product { get; set; }
        public int Quantity { get; set; }
        public int UnitCost { get; set; }       // copied at purchase time, never recomputed
        public int Vat { get; set; }
        public int LineTotal { get; set; }      // UnitCost x Quantity + Vat
    }
}