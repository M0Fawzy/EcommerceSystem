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
        public enum CostLayerSource { Purchase, Opening, Adjustment }
        public enum CashDirection { In, Out }
        public enum TripPartyType { Delegate, Carrier }
        public enum StatementPartyType { Supplier, Delegate, Carrier, Client }
        public enum FinanceCategory { OrderPayment, CashHandover, SupplierPayment, VisaRefund, ManualRevenue, ManualExpense, TripFee, CarrierCash, VatPayment }
        public enum ReportGroupBy { Day, Week, Month }
        public enum AccountType { Asset, Liability, Equity, Revenue, Expense }
        public enum JournalKind { Normal, Reversal }
        public enum JournalPartyType { None, Supplier, Delegate, Carrier, Client }
        public enum JournalSource
        {
            Opening, Purchase, SupplierPayment, Sale, Handover, FailedDelivery, Return,
            TripFeeEarned, TripFeeSettled, ManualRevenue, ManualExpense, StocktakeLoss, StocktakeGain, VatSettlement, OrderPlaced, OrderRejected, OpeningStock
        }
    }
}
