using System;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject
{
    public class CostLayerDto
    {
        public CostLayerSource Source { get; set; }
        public DateTime ReceivedAt { get; set; }
        public int QuantityReceived { get; set; }
        public int QuantityRemaining { get; set; }
        public int UnitCost { get; set; }
        public int? PurchaseId { get; set; }

    }
    public class OpeningCostsResultDto
    {
        public int LayersCreated { get; set; }
        public int PricesChanged { get; set; }
    }
}