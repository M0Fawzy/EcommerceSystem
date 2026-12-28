using Acme.MyProject.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Polly;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject
{
    [Authorize]
    public class ReturnRequestAppService : ApplicationService, IReturnRequestAppService
    {
        private readonly IRepository<ReturnRequest, int> _returnRepository;
        private readonly IRepository<Inventory, int> _InventoryRepository;
        private readonly IRepository<StockMovement, int> _stockMovementRepository;

        private readonly IRepository<Order, int> _orderRepository;
        private readonly StockMovementRecorder _stockMovementRecorder;
        private readonly WalletRecorder _walletRecorder;
        private readonly CostLayerRecorder _costLayerRecorder;
        private readonly IRepository<Carrier, int> _carrierRepository;
        private readonly JournalPoster _journalPoster;

        public ReturnRequestAppService(IRepository<ReturnRequest, int> returnRepository,
            IRepository<Order, int> orderRepository, StockMovementRecorder stockMovementRecorder, WalletRecorder walletRecorder, IRepository<Inventory, int> inventoryRepository, IRepository<StockMovement, int> stockMovementRepository, CostLayerRecorder costLayerRecorder, IRepository<Carrier, int> carrierRepository, JournalPoster journalPoster)
        {
            _returnRepository = returnRepository;
            _orderRepository = orderRepository;
            _stockMovementRecorder = stockMovementRecorder;
            _walletRecorder = walletRecorder;
            _InventoryRepository = inventoryRepository;
            _stockMovementRepository = stockMovementRepository;
            _costLayerRecorder = costLayerRecorder;
            _carrierRepository = carrierRepository;
            _journalPoster = journalPoster;
        }

        public async Task RequestAsync(int orderId, ReturnReason reason, string? note)
        {
            if (!System.Enum.IsDefined(typeof(ReturnReason), reason))
            {
                throw new UserFriendlyException("Choose a valid reason");
            }
            note = note?.Trim();
            if (note != null && note.Length > ReturnRequestConsts.MaxNoteLength)
            {
                throw new UserFriendlyException($"The note must be at most {ReturnRequestConsts.MaxNoteLength} characters");
            }
            if (reason == ReturnReason.Other && string.IsNullOrWhiteSpace(note))
            {
                throw new UserFriendlyException("Please describe the reason");
            }

            var uid = CurrentUser.Id;
            var order = await _orderRepository.FindAsync(o => o.Id == orderId && o.UserId == uid);
            if (order == null)
            {
                throw new EntityNotFoundException(typeof(Order), orderId);
            }
            if (order.OrderStatus != Order.Status.Accepted)
            {
                throw new UserFriendlyException("Only accepted orders can be returned");
            }
            // an order handled by a delegate must have been delivered before it can be returned
            if (order.DeliveryAgentId != null && order.DeliveryStatus != DeliveryStatus.Delivered)
            {
                throw new UserFriendlyException("Only delivered orders can be returned");
            }
            if (await _returnRepository.AnyAsync(r => r.OrderId == orderId && r.Status != ReturnStatus.Rejected))
            {
                throw new UserFriendlyException("A return was already requested for this order");
            }

            await _returnRepository.InsertAsync(new ReturnRequest
            {
                OrderId = orderId,
                UserId = (Guid)uid,
                Reason = reason,
                Note = string.IsNullOrWhiteSpace(note) ? null : note,
                Status = ReturnStatus.Pending,
                Date = DateTime.Now
            }, autoSave: true);
        }

        public async Task<List<ReturnRequestDto>> GetMyListAsync()
        {
            var uid = CurrentUser.Id;
            var queryable = await _returnRepository.GetQueryableAsync();
            return await queryable
                .Where(r => r.UserId == uid)
                .Select(r => new ReturnRequestDto { Id = r.Id, OrderId = r.OrderId, Status = r.Status, Date = r.Date, Reason = r.Reason, Note = r.Note })
                .ToListAsync();
        }

        [Authorize(Roles = "admin")]
        public async Task<List<ReturnRequestDto>> GetListAsync()
        {
            var queryable = await _returnRepository.GetQueryableAsync();
            var requests = await queryable
                .Include(o => o.Carrier).Include(r => r.Order).ThenInclude(o => o.OrderProducts).ThenInclude(p => p.Product)
                .OrderByDescending(r => r.Id)
                .Take(50)
                .ToListAsync();
            return requests.Select(r => new ReturnRequestDto
            {
                Id = r.Id,
                OrderId = r.OrderId,
                Status = r.Status,
                Date = r.Date,
                CustomerName = r.Order.Name,
                Reason = r.Reason,
                Note = r.Note,
                CarrierName = r.Carrier?.Name,
                Lines = r.Order.OrderProducts.Select(p => p.quantity + "x " + p.Product.Name).ToList()
            }).ToList();
        }

        [Authorize(Roles = "admin")]
        public async Task AcceptAsync(int id, int carrierId)
        {
            var request = await _returnRepository.GetAsync(id);
            if (request.Status != ReturnStatus.Pending)
            {
                return;
            }

            // validate before anything is written
            var carrier = await _carrierRepository.FindAsync(carrierId);
            if (carrier == null || !carrier.IsActive)
            {
                throw new UserFriendlyException("Choose an active shipping carrier");
            }

            
                var movementQuery = await _stockMovementRepository.GetQueryableAsync();
                var issues = await movementQuery
                    .Where(m => m.OrderId == request.OrderId && m.Type == StockMovementType.Issue && m.WarehouseId != null)
                    .ToListAsync();
                if (!issues.Any())
                {
                    throw new UserFriendlyException("No stock movements were found for this order");
                }

                var productIds = issues.Select(m => m.ProductId).Distinct().ToList();
                var inventoryQuery = await _InventoryRepository.GetQueryableAsync();
                var inventories = await inventoryQuery.Where(i => productIds.Contains(i.ProductId)).ToListAsync();
                if (inventories.Count != productIds.Count)
                {
                    throw new UserFriendlyException("An inventory record is missing");
                }

                foreach (var movement in issues)
                {
                    var inventory = inventories.First(i => i.ProductId == movement.ProductId);
                    await _stockMovementRecorder.ApplyAsync(
                        inventory, movement.WarehouseId!.Value, -movement.Quantity, StockMovementType.Return, request.OrderId);
                }
            await _costLayerRecorder.RestoreOrderAsync(request.OrderId);
            // refund the whole order to the customer's wallet (damaged goods too, only the restock is skipped)
            var orderQuery = await _orderRepository.GetQueryableAsync();
            var refund = await orderQuery
                .Where(o => o.Id == request.OrderId)
                .SelectMany(o => o.OrderProducts)
                .SumAsync(p => p.price * p.quantity);
            if (refund > 0)
            {
                await _walletRecorder.CreditAsync(request.UserId, refund, WalletTransactionType.Refund, request.OrderId, request.Id);
            }
            request.CarrierId = carrierId;
            request.Status = ReturnStatus.Accepted;
            await _returnRepository.UpdateAsync(request, autoSave: true);
            await _journalPoster.PostReturnAsync(request);
        }

        [Authorize(Roles = "admin")]
        public async Task RejectAsync(int id)
        {
            var request = await _returnRepository.GetAsync(id);
            if (request.Status == ReturnStatus.Pending)
            {
                request.Status = ReturnStatus.Rejected;
                await _returnRepository.UpdateAsync(request, autoSave: true);
            }
        }
    }
}
