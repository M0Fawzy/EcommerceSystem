using Acme.MyProject.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;

namespace Acme.MyProject
{
    [Authorize]
    public class WalletAppService : ApplicationService, IWalletAppService
    {
        private readonly IRepository<Wallet, int> _walletRepository;
        private readonly IRepository<WalletTransaction, int> _transactionRepository;

        public WalletAppService(
            IRepository<Wallet, int> walletRepository,
            IRepository<WalletTransaction, int> transactionRepository)
        {
            _walletRepository = walletRepository;
            _transactionRepository = transactionRepository;
        }

        public async Task<int> GetBalanceAsync()
        {
            var uid = CurrentUser.Id!.Value;
            var wallet = await _walletRepository.FindAsync(w => w.UserId == uid);
            return wallet?.Balance ?? 0;
        }

        public async Task<WalletDto> GetAsync()
        {
            var uid = CurrentUser.Id!.Value;
            var wallet = await _walletRepository.FindAsync(w => w.UserId == uid);
            if (wallet == null)
            {
                return new WalletDto();
            }

            var queryable = await _transactionRepository.GetQueryableAsync();
            var items = await queryable
                .Where(t => t.WalletId == wallet.Id)
                .OrderByDescending(t => t.Date).ThenByDescending(t => t.Id)
                .Take(50)
                .Select(t => new WalletTransactionDto
                {
                    Date = t.Date,
                    Type = t.Type,
                    Amount = t.Amount,
                    BalanceAfter = t.BalanceAfter,
                    OrderId = t.OrderId
                })
                .ToListAsync();

            return new WalletDto { Balance = wallet.Balance, Transactions = items };
        }
    }
}