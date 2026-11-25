using Acme.MyProject.Entities;
using System;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject
{
    public class WalletRecorder : ITransientDependency
    {
        private readonly IRepository<Wallet, int> _walletRepository;
        private readonly IRepository<WalletTransaction, int> _transactionRepository;

        public WalletRecorder(
            IRepository<Wallet, int> walletRepository,
            IRepository<WalletTransaction, int> transactionRepository)
        {
            _walletRepository = walletRepository;
            _transactionRepository = transactionRepository;
        }

        public async Task<int> GetBalanceAsync(Guid userId)
        {
            var wallet = await _walletRepository.FindAsync(w => w.UserId == userId);
            return wallet?.Balance ?? 0;
        }

        public Task CreditAsync(Guid userId, int amount, WalletTransactionType type, int? orderId = null, int? returnRequestId = null)
        {
            if (amount <= 0)
            {
                throw new UserFriendlyException("Amount must be greater than zero");
            }
            return ApplyAsync(userId, amount, type, orderId, returnRequestId);
        }

        public Task DebitAsync(Guid userId, int amount, WalletTransactionType type, int? orderId = null)
        {
            if (amount <= 0)
            {
                throw new UserFriendlyException("Amount must be greater than zero");
            }
            return ApplyAsync(userId, -amount, type, orderId, null);
        }

        // Changes the balance and writes the history row together.
        private async Task ApplyAsync(Guid userId, int signedAmount, WalletTransactionType type, int? orderId, int? returnRequestId)
        {
            var wallet = await _walletRepository.FindAsync(w => w.UserId == userId);
            if (wallet == null)
            {
                wallet = await _walletRepository.InsertAsync(new Wallet { UserId = userId, Balance = 0 }, autoSave: true);
            }

            if (wallet.Balance + signedAmount < 0)
            {
                throw new UserFriendlyException("Your wallet balance is not enough");
            }

            wallet.Balance += signedAmount;
            await _walletRepository.UpdateAsync(wallet, autoSave: true);

            await _transactionRepository.InsertAsync(new WalletTransaction
            {
                WalletId = wallet.Id,
                Type = type,
                Amount = signedAmount,
                BalanceAfter = wallet.Balance,
                Date = DateTime.Now,
                OrderId = orderId,
                ReturnRequestId = returnRequestId
            }, autoSave: true);
        }
    }
}