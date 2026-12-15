using System;
using Volo.Abp.Application.Dtos;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject
{
    public class GetFinanceEntryListDto : PagedAndSortedResultRequestDto
    {
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        public CashDirection? Direction { get; set; }
    }

    public class FinanceEntryDto : EntityDto<int>
    {
        public DateTime Date { get; set; }
        public CashDirection Direction { get; set; }
        public FinanceCategory Category { get; set; }
        public int Amount { get; set; }
        public string? Description { get; set; }
        public int? BalanceAfter { get; set; }      // null when a direction filter is on
    }

    public class CashSummaryDto
    {
        public int TotalIn { get; set; }            // TCI
        public int TotalOut { get; set; }           // TCO
        public int NetCashFlow { get; set; }        // NCF = TCI - TCO
        public int OpeningBalance { get; set; }
        public int ClosingBalance { get; set; }
    }

    public class CreateFinanceEntryDto
    {
        public bool IsRevenue { get; set; }
        public int Amount { get; set; }
        public string? Description { get; set; }
    }
}