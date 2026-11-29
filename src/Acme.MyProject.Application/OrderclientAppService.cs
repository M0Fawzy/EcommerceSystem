using Acme.MyProject.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;

namespace Acme.MyProject
{
    public class OrderclientAppService : ApplicationService, IOrderclientAppService
    {
        private readonly IRepository<Order, int> _orderRepository;
        public OrderclientAppService(IRepository<Order, int> orderRepository)
        {
            _orderRepository = orderRepository;
        }
        public async Task<OrderDto> GetAsync(int id)
        {
            var uid = CurrentUser.Id;
            var queryable = await _orderRepository.GetQueryableAsync();
            var order = await queryable.Include(o => o.OrderProducts).ThenInclude(p => p.Product).Include(o => o.OrderProducts).ThenInclude(p => p.Offer).FirstOrDefaultAsync(i => i.Id == id);
            if (order == null)
            {
                throw new EntityNotFoundException(typeof(Order), id);
            }
            if (order.UserId == uid)
            {
                return ObjectMapper.Map<Order, OrderDto>(order);
            }
            else
                throw new EntityNotFoundException(typeof(Order), id);
        }

        public async Task<PagedResultDto<OrderDto>> GetListAsync(PagedAndSortedResultRequestDto input)
        {
            var uid = CurrentUser.Id;
            var queryable = await _orderRepository.GetQueryableAsync();
            var mine = queryable.Where(o => o.UserId == uid);
            var total = await mine.CountAsync();
            var orders = await mine
                .Include(o => o.OrderProducts).ThenInclude(p => p.Product)
                .Include(o => o.OrderProducts).ThenInclude(p => p.Offer)
                .OrderByDescending(o => o.Date).ThenByDescending(o => o.Id)
                .Skip(input.SkipCount).Take(input.MaxResultCount)
                .ToListAsync();
            return new PagedResultDto<OrderDto>(total, ObjectMapper.Map<List<Order>, List<OrderDto>>(orders));
        }
    }
}
