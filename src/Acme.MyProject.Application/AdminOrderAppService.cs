using Acme.MyProject.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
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
    [Authorize(Roles = "admin")]
    public class AdminOrderAppService: ApplicationService, IAdminOrderAppService
    {
        private readonly IRepository<Order, int> _OrderRepository;
        private readonly IRepository<Inventory, int> _InventoryRepository;
        private readonly StockMovementRecorder _stockMovementRecorder;
        private readonly WalletRecorder _walletRecorder;
        private readonly IRepository<Carrier, int> _carrierRepository;
        private readonly IRepository<DeliveryAgent, int> _agentRepository;
        private readonly FinanceRecorder _financeRecorder;
        private readonly JournalPoster _journalPoster;


        public AdminOrderAppService(IRepository<Order, int> orderRepository, IRepository<Inventory, int> InventoryRepository, StockMovementRecorder stockMovementRecorder, WalletRecorder walletRecorder,IRepository<Carrier, int> carrierRepository, IRepository<DeliveryAgent, int> agentRepository, FinanceRecorder financeRecorder, JournalPoster journalPoster)
        {
            _OrderRepository = orderRepository;
            _InventoryRepository = InventoryRepository;
            _stockMovementRecorder = stockMovementRecorder;
            _walletRecorder = walletRecorder;
            _carrierRepository = carrierRepository;
            _agentRepository = agentRepository;
            _financeRecorder = financeRecorder;
            _journalPoster = journalPoster;
        }



        public async Task<OrderDto> GetAsync(int id)
        {
            var queryable = await _OrderRepository.GetQueryableAsync();
            var order= await queryable.Include(o => o.Carrier).Include(o=>o.OrderProducts).ThenInclude(p=>p.Product).ThenInclude(i=>i.Inventory).Include(o => o.OrderProducts).ThenInclude(p => p.Offer).Include(o => o.DeliveryAgent).ThenInclude(a => a.User).FirstOrDefaultAsync(i=>i.Id==id);
            if (order == null)
            {
                throw new EntityNotFoundException(typeof(Order), id);

            }
            return ObjectMapper.Map<Order, OrderDto>(order);
        }

        public async Task<PagedResultDto<OrderDto>> GetListAsync(PagedAndSortedResultRequestDto input)
        {
            var queryable = await _OrderRepository.GetQueryableAsync();
            var total = await queryable.CountAsync();
            var orders = await queryable
                .Include(o => o.Carrier)
                .Include(o => o.OrderProducts).ThenInclude(p => p.Product)
                .Include(o => o.OrderProducts).ThenInclude(p => p.Offer).Include(o => o.DeliveryAgent).ThenInclude(a => a.User)
                .OrderBy(o => o.OrderStatus == Order.Status.Pending ? 0 : 1)
                .ThenBy(o => o.Date).ThenBy(o => o.Id)      // Id makes the order stable between pages
                .Skip(input.SkipCount).Take(input.MaxResultCount)
                .ToListAsync();
            return new PagedResultDto<OrderDto>(total, ObjectMapper.Map<List<Order>, List<OrderDto>>(orders));
        }
        public async Task AcceptAsync(int id, int? carrierId, int? deliveryAgentId)
        {
            // exactly one way of delivering
            if ((carrierId == null) == (deliveryAgentId == null))
            {
                throw new UserFriendlyException("Choose either a carrier or a delegate");
            }

            var queryable = await _OrderRepository.GetQueryableAsync();
            var order = await queryable
                .Include(o => o.OrderProducts).ThenInclude(p => p.Product).ThenInclude(i => i.Inventory)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (order == null)
            {
                throw new EntityNotFoundException(typeof(Order), id);
            }
            if (order.OrderStatus != Order.Status.Pending)
            {
                return;
            }

            // validate before anything is written
            if (carrierId != null)
            {
                var carrier = await _carrierRepository.FindAsync(carrierId.Value);
                if (carrier == null || !carrier.IsActive)
                {
                    throw new UserFriendlyException("Choose an active shipping carrier");
                }
            }
            else
            {
                var agent = await _agentRepository.FindAsync(deliveryAgentId!.Value);
                if (agent == null || !agent.IsActive)
                {
                    throw new UserFriendlyException("Choose an active delegate");
                }
            }

            var lines = order.OrderProducts
                .GroupBy(op => op.ProductId)
                .Select(g => new { Product = g.First().Product, Quantity = g.Sum(op => op.quantity) })
                .ToList();
            foreach (var line in lines)
            {
                if (line.Product.Inventory == null)
                {
                    throw new UserFriendlyException(line.Product.Name + " has no inventory record");
                }
            }

            await _stockMovementRecorder.IssueAsync(
                lines.Select(l => new IssueLine(l.Product.Inventory, l.Product.Name ?? "", l.Quantity)).ToList(),
                order.Id);

            order.CarrierId = carrierId;
            order.DeliveryAgentId = deliveryAgentId;
            if (deliveryAgentId != null)
            {
                order.DeliveryStatus = DeliveryStatus.Assigned;
                order.AssignedAt = DateTime.Now;
            }
            order.OrderStatus = Order.Status.Accepted;
            if (carrierId != null)
            {
                order.TripFee = FinanceConsts.TripFee;
                order.TripFeeDate = DateTime.Now;
            }
            await _OrderRepository.UpdateAsync(order, autoSave: true);

            var paid = order.OrderProducts.Sum(p => p.price * p.quantity);
            if (order.Payment == PaymentMethods.Visa)
            {
                await _financeRecorder.RecordInAsync(FinanceCategory.OrderPayment, paid,
                    $"Visa payment, order #{order.Id}", order.Id);
            }
            else if (carrierId != null && order.Payment == PaymentMethods.CashOnDelivery)
            {
                await _financeRecorder.RecordInAsync(FinanceCategory.CarrierCash, paid,
                    $"Cash on delivery via carrier, order #{order.Id}", order.Id);
            }

            if (carrierId != null)
            {
                await _journalPoster.PostTripFeeEarnedAsync(order.Id);      // every carrier order earns the fee
            }
            await _journalPoster.PostSaleAsync(order.Id);

        }

        public async Task RejectAsync(int id)
        {
            var queryable = await _OrderRepository.GetQueryableAsync();
            var order = await queryable.Include(o => o.OrderProducts).FirstOrDefaultAsync(o => o.Id == id);
            if (order == null)
            {
                throw new EntityNotFoundException(typeof(Order), id);
            }
            if (order.OrderStatus != Order.Status.Pending)
            {
                return;
            }

            if (order.Payment == "wallet")
            {
                var total = order.OrderProducts.Sum(p => p.price * p.quantity);
                if (total > 0)
                {
                    await _walletRecorder.CreditAsync(order.UserId, total, WalletTransactionType.Reversal, order.Id);
                }
            }

            order.OrderStatus = Order.Status.Rejected;
            await _OrderRepository.UpdateAsync(order, autoSave: true);
            await _journalPoster.PostRejectedAsync(order.Id);
        }
    }
}
