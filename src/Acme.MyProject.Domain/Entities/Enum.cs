using System;
using System.Collections.Generic;
using System.Text;

namespace Acme.MyProject.Entities
{
    public class Enum
    {
        public enum QuestionType
        {
            Text,
            MCQ,
            Rating
        }

        public enum StockMovementType
        {
            Opening,
            Receipt,
            Issue,
            Return,
            Adjustment,
            Transfer,
            DeliveryFailed
        }

        public enum ReturnReason
        {
            Other,
            DamagedGoods,
            WrongItem
        }
        public enum ReturnStatus { Pending, Accepted, Rejected }

        public enum WalletTransactionType
        {
            Refund,
            Payment,
            Reversal
        }
        public enum DeliveryStatus { None, Assigned, OutForDelivery, Delivered, Failed }
        public enum SupplierPaymentType { DownPayment, DebtPayment }
    }
}
