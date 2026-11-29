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

        public AdminOrderAppService(IRepository<Order, int> orderRepository, IRepository<Inventory, int> InventoryRepository, StockMovementRecorder stockMovementRecorder, WalletRecorder walletRecorder,IRepository<Carrier, int> carrierRepository)
        {
            _OrderRepository = orderRepository;
            _InventoryRepository = InventoryRepository;
            _stockMovementRecorder = stockMovementRecorder;
            _walletRecorder = walletRecorder;
            _carrierRepository = carrierRepository;
            
        }



        public async Task<OrderDto> GetAsync(int id)
        {
            var queryable = await _OrderRepository.GetQueryableAsync();
            var order= await queryable.Include(o => o.Carrier).Include(o=>o.OrderProducts).ThenInclude(p=>p.Product).ThenInclude(i=>i.Inventory).Include(o => o.OrderProducts).ThenInclude(p => p.Offer).FirstOrDefaultAsync(i=>i.Id==id);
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
                .Include(o => o.OrderProducts).ThenInclude(p => p.Offer)
                .OrderBy(o => o.OrderStatus == Order.Status.Pending ? 0 : 1)
                .ThenBy(o => o.Date).ThenBy(o => o.Id)      // Id makes the order stable between pages
                .Skip(input.SkipCount).Take(input.MaxResultCount)
                .ToListAsync();
            return new PagedResultDto<OrderDto>(total, ObjectMapper.Map<List<Order>, List<OrderDto>>(orders));
        }
        public async Task AcceptAsync(int id, int carrierId)
        {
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
            var carrier = await _carrierRepository.FindAsync(carrierId);
            if (carrier == null || !carrier.IsActive)
            {
                throw new UserFriendlyException("Choose an active shipping carrier");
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
            order.OrderStatus = Order.Status.Accepted;
            await _OrderRepository.UpdateAsync(order, autoSave: true);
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
        }
    }
}
