using System.Collections.Generic;

namespace Acme.MyProject
{
    public class ReportPointDto
    {
        public string Label { get; set; } = "";
        public int GrossSales { get; set; }
        public int Returns { get; set; }
        public int NetSales { get; set; }
        public int CostOfGoods { get; set; }
        public int GrossProfit { get; set; }
        public int Orders { get; set; }
    }

    public class ReportSummaryDto
    {
        public int GrossSales { get; set; }
        public int Returns { get; set; }
        public int NetSales { get; set; }
        public int CostOfGoods { get; set; }
        public int GrossProfit { get; set; }
        public double MarginPercent { get; set; }
        public int Orders { get; set; }
        public int UnitsSold { get; set; }
        public int AverageOrderValue { get; set; }
        public int PurchasesTotal { get; set; }
        public int CashIn { get; set; }
        public int CashOut { get; set; }
        public int NetCashFlow { get; set; }
        public int OutputVat { get; set; }      // VAT inside sales, minus VAT inside returns
        public int InputVat { get; set; }       // VAT paid on purchases
        public int VatPayable { get; set; }     // output minus input
    }

    public class TopProductDto
    {
        public string Name { get; set; } = "";
        public int Units { get; set; }
        public int Revenue { get; set; }
    }

    public class SalesReportDto
    {
        public ReportSummaryDto Summary { get; set; } = new();
        public List<ReportPointDto> Points { get; set; } = new();
        public List<TopProductDto> TopProducts { get; set; } = new();
    }

    public class ForecastRowDto
    {
        public string Name { get; set; } = "";
        public int UnitsInWindow { get; set; }
        public double ExpectedUnits { get; set; }       // units per period
        public double AverageUnitPrice { get; set; }
        public int ForecastRevenue { get; set; }        // expected units x average unit price
        public int CurrentStock { get; set; }
        public int Shortfall { get; set; }              // units to buy to cover the expected sales
    }

    public class ForecastDto
    {
        public int Periods { get; set; }
        public int PeriodDays { get; set; }
        public int TotalForecastRevenue { get; set; }
        public List<ForecastRowDto> Rows { get; set; } = new();
    }
}