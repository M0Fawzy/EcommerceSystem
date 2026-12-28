using Acme.MyProject.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject
{
    [Authorize(Roles = AppRoles.Delegate)]
    public class DeliveryAppService : ApplicationService, IDeliveryAppService
    {
        private readonly IRepository<DeliveryAgent, int> _agentRepository;
        private readonly IRepository<AgentHandover, int> _handoverRepository;
        private readonly IRepository<Order, int> _orderRepository;
        private readonly StockMovementRecorder _stockMovementRecorder;
        private readonly WalletRecorder _walletRecorder;
        private readonly FinanceRecorder _financeRecorder;
        private readonly JournalPoster _journalPoster;

        public DeliveryAppService(
            IRepository<DeliveryAgent, int> agentRepository,
            IRepository<AgentHandover, int> handoverRepository,
            IRepository<Order, int> orderRepository,
            StockMovementRecorder stockMovementRecorder,
            WalletRecorder walletRecorder,
            FinanceRecorder financeRecorder,
            JournalPoster journalPoster)
        {
            _agentRepository = agentRepository;
            _handoverRepository = handoverRepository;
            _orderRepository = orderRepository;
            _stockMovementRecorder = stockMovementRecorder;
            _walletRecorder = walletRecorder;
            _financeRecorder = financeRecorder;
            _journalPoster = journalPoster;
        }

        public async Task<PagedResultDto<DeliveryDto>> GetMyListAsync(GetDeliveryListDto input)
        {
            var agent = await GetCurrentAgentAsync();
            var query = await _orderRepository.GetQueryableAsync();

            // only this delegate's orders: this filter is the security boundary
            var mine = query.Where(o => o.DeliveryAgentId == agent.Id);
            mine = input.Completed
                ? mine.Where(o => o.DeliveryStatus == DeliveryStatus.Delivered || o.DeliveryStatus == DeliveryStatus.Failed)
                : mine.Where(o => o.DeliveryStatus == DeliveryStatus.Assigned || o.DeliveryStatus == DeliveryStatus.OutForDelivery);

            var total = await mine.CountAsync();
            var orders = await mine
                .Include(o => o.OrderProducts).ThenInclude(p => p.Product)
                .OrderByDescending(o => o.AssignedAt).ThenByDescending(o => o.Id)
                .Skip(input.SkipCount).Take(input.MaxResultCount)
                .ToListAsync();

            var items = orders.Select(o => new DeliveryDto
            {
                OrderId = o.Id,
                AssignedAt = o.AssignedAt,
                CustomerName = o.Name,
                Phone = o.PhoneNumber,
                Address = o.Address,
                MapLink = o.MapLink,
                Payment = o.Payment,
                Status = o.DeliveryStatus,
                AmountToCollect = o.Payment == PaymentMethods.CashOnDelivery ? OrderTotal(o) : 0,
                FailureReason = o.FailureReason,
                Lines = o.OrderProducts.Select(p => p.quantity + "x " + p.Product.Name).ToList()
            }).ToList();

            return new PagedResultDto<DeliveryDto>(total, items);
        }

        public async Task<int> GetMyBalanceAsync()
        {
            var agent = await GetCurrentAgentAsync();
            var orders = await _orderRepository.GetQueryableAsync();
            var collected = await orders.Where(o => o.DeliveryAgentId == agent.Id).SumAsync(o => o.CollectedAmount);
            var handovers = await _handoverRepository.GetQueryableAsync();
            var handed = await handovers.Where(h => h.DeliveryAgentId == agent.Id).SumAsync(h => h.Amount);
            return collected - handed;
        }

        public async Task StartAsync(int orderId)
        {
            var order = await LoadOwnOrderAsync(orderId);
            if (order.DeliveryStatus != DeliveryStatus.Assigned)
            {
                return;
            }
            order.DeliveryStatus = DeliveryStatus.OutForDelivery;
            await _orderRepository.UpdateAsync(order, autoSave: true);
        }

        public async Task DeliveredAsync(int orderId)
        {
            var order = await LoadOwnOrderAsync(orderId);
            if (!IsOpen(order))
            {
                return;                                  // already finished: a double click records nothing twice
            }
            order.DeliveryStatus = DeliveryStatus.Delivered;
            order.CompletedAt = DateTime.Now;
            order.CollectedAmount = order.Payment == PaymentMethods.CashOnDelivery ? OrderTotal(order) : 0;
            order.TripFee = FinanceConsts.TripFee;
            order.TripFeeDate = DateTime.Now;
            await _orderRepository.UpdateAsync(order, autoSave: true);
            await _journalPoster.PostTripFeeEarnedAsync(order.Id);
        }

        public async Task FailedAsync(int orderId, string reason)
        {
            reason = reason?.Trim();
            if (string.IsNullOrWhiteSpace(reason))
            {
                throw new UserFriendlyException("Please write the reason");
            }
            if (reason.Length > DeliveryAgentConsts.MaxReasonLength)
            {
                throw new UserFriendlyException($"The reason must be at most {DeliveryAgentConsts.MaxReasonLength} characters");
            }

            var order = await LoadOwnOrderAsync(orderId);
            if (!IsOpen(order))
            {
                return;
            }
            order.TripFee = FinanceConsts.TripFee;
            order.TripFeeDate = DateTime.Now;
            await _stockMovementRecorder.RestockOrderAsync(order.Id, StockMovementType.DeliveryFailed);

            // a wallet payment goes back to the wallet; cash was never collected; visa needs a manual refund
            if (order.Payment == PaymentMethods.Wallet)
            {
                var total = OrderTotal(order);
                if (total > 0)
                {
                    await _walletRecorder.CreditAsync(order.UserId, total, WalletTransactionType.Reversal, order.Id);
                }
            }
            else if (order.Payment == PaymentMethods.Visa)
            {
                await _financeRecorder.RecordOutAsync(FinanceCategory.VisaRefund, OrderTotal(order),
                    $"Visa refund (manual), order #{order.Id}", order.Id);
            }

            order.DeliveryStatus = DeliveryStatus.Failed;
            order.FailureReason = reason;
            order.CompletedAt = DateTime.Now;
            await _orderRepository.UpdateAsync(order, autoSave: true);
            await _journalPoster.PostFailedDeliveryAsync(order.Id);
            await _journalPoster.PostTripFeeEarnedAsync(order.Id);
        }

        private async Task<DeliveryAgent> GetCurrentAgentAsync()
        {
            var uid = CurrentUser.Id;
            var agent = await _agentRepository.FindAsync(a => a.UserId == uid);
            if (agent == null || !agent.IsActive)
            {
                throw new UserFriendlyException("Your delegate account is not active");
            }
            return agent;
        }

        // loads an order only if it is assigned to the logged-in delegate
        private async Task<Order> LoadOwnOrderAsync(int orderId)
        {
            var agent = await GetCurrentAgentAsync();
            var query = await _orderRepository.GetQueryableAsync();
            var order = await query
                .Include(o => o.OrderProducts)
                .FirstOrDefaultAsync(o => o.Id == orderId && o.DeliveryAgentId == agent.Id);
            if (order == null)
            {
                throw new EntityNotFoundException(typeof(Order), orderId);
            }
            return order;
        }

        private static bool IsOpen(Order o) =>
            o.DeliveryStatus == DeliveryStatus.Assigned || o.DeliveryStatus == DeliveryStatus.OutForDelivery;

        private static int OrderTotal(Order o) => o.OrderProducts.Sum(p => p.price * p.quantity);
    }
}