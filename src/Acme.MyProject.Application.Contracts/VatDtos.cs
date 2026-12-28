using System;

namespace Acme.MyProject
{
    public class VatPeriodDto
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public int OutputVat { get; set; }
        public int InputVat { get; set; }
        public int CreditBroughtForward { get; set; }
        public int NetToPay { get; set; }
        public int CreditCarriedForward { get; set; }
        public bool Settled { get; set; }
    }

    public class VatSettlementDto
    {
        public DateTime Date { get; set; }
        public int Year { get; set; }
        public int Month { get; set; }
        public int OutputVat { get; set; }
        public int InputVat { get; set; }
        public int CreditBroughtForward { get; set; }
        public int NetPaid { get; set; }
        public int CreditCarriedForward { get; set; }
    }
}