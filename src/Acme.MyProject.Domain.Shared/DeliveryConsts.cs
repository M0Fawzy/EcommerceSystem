using System;
using System.Collections.Generic;
using System.Text;

namespace Acme.MyProject
{
    public static class AppRoles
    {
        public const string Delegate = "delegate";
        public const string Supplier = "supplier";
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
}
