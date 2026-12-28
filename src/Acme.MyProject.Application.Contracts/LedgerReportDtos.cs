using System;
using System.Collections.Generic;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject
{
    public class AccountDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";
        public AccountType Type { get; set; }
    }

    public class JournalLineViewDto
    {
        public string AccountCode { get; set; } = "";
        public string AccountName { get; set; } = "";
        public int Debit { get; set; }
        public int Credit { get; set; }
        public JournalPartyType PartyType { get; set; }
        public string? PartyKey { get; set; }
        public string PartyName { get; set; } = "";
    }

    public class JournalEntryDto
    {
        public int Id { get; set; }
        public DateTime Date { get; set; }
        public string Description { get; set; } = "";
        public JournalSource Source { get; set; }
        public int? SourceId { get; set; }
        public List<JournalLineViewDto> Lines { get; set; } = new();
    }

    public class LedgerRowDto
    {
        public DateTime Date { get; set; }
        public int EntryId { get; set; }
        public string Description { get; set; } = "";
        public JournalSource Source { get; set; }
        public int Debit { get; set; }
        public int Credit { get; set; }
        public int Balance { get; set; }
        public JournalPartyType PartyType { get; set; }
        public string? PartyKey { get; set; }
        public string PartyName { get; set; } = "";
    }

    public class LedgerDto
    {
        public string AccountName { get; set; } = "";
        public bool DebitNormal { get; set; }
        public int Opening { get; set; }
        public int Closing { get; set; }
        public bool Truncated { get; set; }
        public List<LedgerRowDto> Rows { get; set; } = new();
    }

    public class TrialBalanceRowDto
    {
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";
        public AccountType Type { get; set; }
        public long Debit { get; set; }
        public long Credit { get; set; }
    }

    public class TrialBalanceDto
    {
        public List<TrialBalanceRowDto> Rows { get; set; } = new();
        public long TotalDebit { get; set; }
        public long TotalCredit { get; set; }
        public bool IsBalanced => TotalDebit == TotalCredit;
    }
    public class ProfitLossLineDto
    {
        public string Label { get; set; } = "";
        public int Amount { get; set; }
        public bool IsTotal { get; set; }
        public bool IsDeduction { get; set; }
    }

    public class ProfitLossDto
    {
        public List<ProfitLossLineDto> Lines { get; set; } = new();
        public int NetSales { get; set; }
        public int GrossProfit { get; set; }
        public int NetProfit { get; set; }
        public double GrossMarginPercent { get; set; }
        public double NetMarginPercent { get; set; }
    }
}