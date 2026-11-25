using System;
using System.Collections.Generic;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject
{
    public class WalletDto
    {
        public int Balance { get; set; }
        public List<WalletTransactionDto> Transactions { get; set; } = new();
    }

    public class WalletTransactionDto
    {
        public DateTime Date { get; set; }
        public WalletTransactionType Type { get; set; }
        public int Amount { get; set; }
        public int BalanceAfter { get; set; }
        public int? OrderId { get; set; }
    }
}