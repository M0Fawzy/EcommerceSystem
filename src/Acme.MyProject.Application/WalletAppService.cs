using Acme.MyProject.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using Volo.Abp.Application.Dtos;
using System.Collections.Generic;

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

        public async Task<PagedResultDto<WalletTransactionDto>> GetTransactionsAsync(PagedAndSortedResultRequestDto input)
        {
            var uid = CurrentUser.Id!.Value;
            var wallet = await _walletRepository.FindAsync(w => w.UserId == uid);
            if (wallet == null)
            {
                return new PagedResultDto<WalletTransactionDto>(0, new List<WalletTransactionDto>());
            }

            var queryable = await _transactionRepository.GetQueryableAsync();
            var mine = queryable.Where(t => t.WalletId == wallet.Id);
            var total = await mine.CountAsync();
            var items = await mine
                .OrderByDescending(t => t.Date).ThenByDescending(t => t.Id)
                .Skip(input.SkipCount).Take(input.MaxResultCount)
                .Select(t => new WalletTransactionDto
                {
                    Date = t.Date,
                    Type = t.Type,
                    Amount = t.Amount,
                    BalanceAfter = t.BalanceAfter,
                    OrderId = t.OrderId
                })
                .ToListAsync();

            return new PagedResultDto<WalletTransactionDto>(total, items);
        }
    }
}