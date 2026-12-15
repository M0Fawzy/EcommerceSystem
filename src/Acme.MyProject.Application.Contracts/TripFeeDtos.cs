using System;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject
{
    public class TripFeeLineDto
    {
        public TripPartyType PartyType { get; set; }
        public int PartyId { get; set; }
        public string Name { get; set; } = "";
        public int Trips { get; set; }
        public int Amount { get; set; }
    }

    public class TripFeeSettlementDto
    {
        public DateTime Date { get; set; }
        public TripPartyType PartyType { get; set; }
        public string? Name { get; set; }
        public int Year { get; set; }
        public int Month { get; set; }
        public int TripCount { get; set; }
        public int Amount { get; set; }
    }

    public class TripFeeSettleResultDto
    {
        public int Parties { get; set; }
        public int Trips { get; set; }
        public int Amount { get; set; }
    }
}