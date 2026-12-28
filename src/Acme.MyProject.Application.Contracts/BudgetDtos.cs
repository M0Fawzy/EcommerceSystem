using System.Collections.Generic;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject
{
    public class BudgetRowDto
    {
        public int AccountId { get; set; }
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";
        public AccountType Type { get; set; }
        public int[] Months { get; set; } = new int[12];
    }

    public class BudgetGridDto
    {
        public int Year { get; set; }
        public List<BudgetRowDto> Rows { get; set; } = new();
    }

    public class SaveBudgetRowDto
    {
        public int AccountId { get; set; }
        public int[] Months { get; set; } = new int[12];
    }

    public class SaveBudgetDto
    {
        public int Year { get; set; }
        public List<SaveBudgetRowDto> Rows { get; set; } = new();
    }

    public class BudgetCompareRowDto
    {
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";
        public AccountType Type { get; set; }
        public int Planned { get; set; }
        public int Actual { get; set; }
        public int Variance { get; set; }                   // actual - planned
        public double? VariancePercent { get; set; }
        public bool Favorable { get; set; }
    }

    public class BudgetMonthDto
    {
        public int Month { get; set; }
        public int PlannedProfit { get; set; }
        public int ActualProfit { get; set; }
    }

    public class BudgetCompareDto
    {
        public int Year { get; set; }
        public int FromMonth { get; set; }
        public int ToMonth { get; set; }
        public int PlannedProfit { get; set; }
        public int ActualProfit { get; set; }
        public List<BudgetCompareRowDto> Rows { get; set; } = new();
        public List<BudgetMonthDto> Months { get; set; } = new();
    }
}