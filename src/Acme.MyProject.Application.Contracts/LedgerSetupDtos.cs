using System;

namespace Acme.MyProject
{
    public class SystemFiguresDto
    {
        public int Cash { get; set; }                   // cash book closing balance
        public int Inventory { get; set; }              // value of the cost layers
        public int DelegateReceivable { get; set; }     // cash on delivery due from delegates
        public int AccountsPayable { get; set; }        // supplier debt
        public int CustomerWallets { get; set; }
        public int AccruedTripFees { get; set; }        // earned, not yet paid
        public int CustomerPrepayments { get; set; }
    }

    public class OpeningProposalDto
    {
        public SystemFiguresDto Figures { get; set; } = new();
        public bool Started { get; set; }
        public DateTime? StartedOn { get; set; }
    }

    public class PostOpeningDto
    {
        public int VatInput { get; set; }               // VAT credit you hold today (ask the accountant)
        public int VatPayable { get; set; }             // VAT you owe the government today
    }

    public class TieOutRowDto
    {
        public string Account { get; set; } = "";
        public int Ledger { get; set; }
        public int System { get; set; }
        public int Difference => Ledger - System;
    }
}