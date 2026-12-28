using System;
using System.Collections.Generic;
using System.Text;

namespace Acme.MyProject
{
    public static class AppRoles
    {
        public const string Delegate = "delegate";
    }

    public static class PaymentMethods
    {
        public const string Visa = "visa";
        public const string CashOnDelivery = "cash on delivery";
        public const string Wallet = "wallet";
    }

    public static class DeliveryAgentConsts
    {
        public const int MaxVehicleLength = 50;
        public const int MaxPlateLength = 20;
        public const int MaxReasonLength = 200;
        public const int MaxNoteLength = 200;
    }
    public static class FinanceConsts
    {
        public const int VatPercent = 14;
        public const int ProfitMarkup = 5;              // flat amount added to cost + VAT
        public const int MaxNoteLength = 200;
        public const int MaxUnitCost = 100000;
        public const int MaxQuantity = 10000;
        public const int TripFee = 10;
    }
    public static class VatMath
    {
        private static int Rate => FinanceConsts.VatPercent;

        // VAT contained in a price that already includes it (rounded to a whole pound)
        public static int VatIn(int gross) => (int)(((long)gross * Rate + (100 + Rate) / 2) / (100 + Rate));

        public static int NetOf(int gross) => gross - VatIn(gross);

        // the customer price for a unit with this cost: (cost + markup) plus VAT
        public static int PriceFor(int unitCost) => (int)(((long)(unitCost + FinanceConsts.ProfitMarkup) * (100 + Rate) + 50) / 100);

        // the opposite, used for the opening-cost guess
        public static int CostFromPrice(int price) =>
            Math.Max(0, (int)(((long)price * 100 + (100 + Rate) / 2) / (100 + Rate)) - FinanceConsts.ProfitMarkup);
    }
}
