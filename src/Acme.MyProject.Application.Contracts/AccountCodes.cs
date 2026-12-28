using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject
{
    public static class AccountCodes
    {
        public const string Cash = "1010";
        public const string Inventory = "1100";
        public const string DelegateReceivable = "1200";
        public const string VatInput = "1300";
        public const string AccountsPayable = "2100";
        public const string CustomerWallets = "2200";
        public const string AccruedTripFees = "2300";
        public const string VatPayable = "2400";
        public const string OwnerCapital = "3100";
        public const string Sales = "4100";
        public const string SalesReturns = "4200";
        public const string OtherRevenue = "4900";
        public const string CostOfGoodsSold = "5100";
        public const string TripFeeExpense = "5200";
        public const string OtherExpenses = "5300";
        public const string InventoryAdjustments = "5400";
        public const string CustomerPrepayments = "2500";

        public static readonly (string Code, string Name, AccountType Type)[] Defaults =
        {
            (Cash, "Cash", AccountType.Asset),
            (Inventory, "Inventory", AccountType.Asset),
            (DelegateReceivable, "Delegate cash receivable", AccountType.Asset),
            (VatInput, "VAT input", AccountType.Asset),
            (AccountsPayable, "Accounts payable (suppliers)", AccountType.Liability),
            (CustomerWallets, "Customer wallet balances", AccountType.Liability),
            (AccruedTripFees, "Accrued trip fees", AccountType.Liability),
            (VatPayable, "VAT payable", AccountType.Liability),
            (OwnerCapital, "Owner capital", AccountType.Equity),
            (Sales, "Sales", AccountType.Revenue),
            (SalesReturns, "Sales returns", AccountType.Revenue),
            (OtherRevenue, "Other revenue", AccountType.Revenue),
            (CostOfGoodsSold, "Cost of goods sold", AccountType.Expense),
            (TripFeeExpense, "Trip fee expense", AccountType.Expense),
            (OtherExpenses, "Other expenses", AccountType.Expense),
            (InventoryAdjustments, "Inventory adjustments", AccountType.Expense),
            (CustomerPrepayments, "Customer prepayments (pending orders)", AccountType.Liability)
        };
    }
}