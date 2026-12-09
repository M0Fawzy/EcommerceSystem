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
}
