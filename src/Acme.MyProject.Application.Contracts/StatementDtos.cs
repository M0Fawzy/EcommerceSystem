using System;
using System.Collections.Generic;

namespace Acme.MyProject
{
    public class StatementPartyDto
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
    }

    public class StatementRowDto
    {
        public DateTime Date { get; set; }
        public int Sort { get; set; }               // order inside the same moment
        public string Type { get; set; } = "";
        public string Reference { get; set; } = "";
        public int? PurchaseId { get; set; }        // lets the page open the receipt
        public string? Description { get; set; }
        public int? Quantity { get; set; }
        public int? UnitPrice { get; set; }
        public int? Vat { get; set; }
        public int Amount { get; set; }             // + they owe us / we were paid, - we owe them
        public int? Balance { get; set; }
    }

    public class StatementDto
    {
        public bool ShowBalance { get; set; }
        public int Opening { get; set; }
        public int Closing { get; set; }
        public List<StatementRowDto> Rows { get; set; } = new();
    }
}