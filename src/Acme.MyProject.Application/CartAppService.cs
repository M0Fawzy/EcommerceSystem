using Acme.MyProject.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using static Acme.MyProject.Entities.Enum;
using Volo.Abp.Users;

namespace Acme.MyProject
{
    [Authorize]
    public class CartAppService : ApplicationService, ICartAppService
    {
        private readonly IRepository<Cart,int> _CartRepository;
        private readonly StockMovementRecorder _stockMovementRecorder;
        private readonly IRepository<Order, int> _OrderRepository;
        private readonly IRepository<OrderProduct,int> _OrderProductRepository;
        private readonly IRepository<Inventory, int> _inventoryRepository;


        public CartAppService( IRepository<Cart,int> CartRepository, IRepository<Order, int> OrderRepository, IRepository<OrderProduct,int> OrderProductRepository, IRepository<Inventory, int> inventoryRepository, StockMovementRecorder stockMovementRecorder)
        {
            _CartRepository=CartRepository;
            _OrderRepository = OrderRepository;
            _OrderProductRepository = OrderProductRepository;
            _inventoryRepository = inventoryRepository;
            _stockMovementRecorder = stockMovementRecorder;
        }
        public async Task Checkout(string Name, string Address, string Payment, string MapLink, string PhoneNumber)
        {
            var uid = CurrentUser.Id;
            var queryable = await _CartRepository.GetQueryableAsync();
            var cart = await queryable.Where(i => i.UserId == uid).OrderBy(c => c.Id).Include(c => c.Product).ThenInclude(s=>s.Inventory).Include(c => c.Offer).ToListAsync();

            if (cart.Any())
            {
                var o = new Order
                {
                    Date = DateTime.Now,
                    UserId = (Guid)uid,
                    Name = Name,
                    Address = Address,
                    Payment = Payment,
                    MapLink = MapLink,
                    PhoneNumber = PhoneNumber,
                    OrderStatus = Order.Status.Pending
                };
                foreach (var group in cart.GroupBy(c => c.ProductId))
                {
                    var product = group.First().Product;
                    if (product.Inventory == null)
                    {
                        throw new UserFriendlyException(product.Name + " is Out of stock");
                    }
                    if (group.Sum(c => c.Quantity) > product.Inventory.CurrentStock)
                    {
                        throw new UserFriendlyException(product.Name + " has only " + product.Inventory.CurrentStock + " Left");
                    }
                }

                await _OrderRepository.InsertAsync(o, autoSave: true);
                var pricedOffers = new HashSet<int>();
                foreach (var item in cart)
                {
                    int price = item.Product.Price;
                    if (item.OfferId != null)
                    {
                        price = pricedOffers.Add(item.OfferId.Value) ? item.Offer.Price : 0;
                    }
                    await _OrderProductRepository.InsertAsync(new OrderProduct
                        {
                        price = price,
                        quantity = item.Quantity,
                        ProductId = item.ProductId,
                        OfferId = item.OfferId,
                        OrderId = o.Id
                    }, autoSave: true);
                }
               await _CartRepository.DeleteManyAsync(cart,autoSave:true);
            }
            else
            {
                throw new EntityNotFoundException(typeof(Cart));
            }
            
        }

        public async Task<CartDto> GetAsync(int id)
        {
            var uid=CurrentUser.Id;
            var queryable = await _CartRepository.GetQueryableAsync();
            var cart = await queryable.Where(i => i.UserId == uid).Include(c => c.Product).Include(c => c.Offer).FirstOrDefaultAsync(p=>p.ProductId==id);
            if (cart == null)
            {
                throw new EntityNotFoundException(typeof(Cart));
            }
            return ObjectMapper.Map<Cart, CartDto>(cart);
        }
        public async Task DeleteAsync(int id)
        {
            var uid = CurrentUser.Id;
            var queryable = await _CartRepository.GetQueryableAsync();
            var cart = await queryable.Where(i => i.UserId == uid).FirstOrDefaultAsync(p => p.Id == id);
            if (cart == null)
            {
                throw new EntityNotFoundException(typeof(Cart));
            }

            if (cart.OfferId == null)
            {
                await _CartRepository.DeleteAsync(cart, autoSave: true);
            }
            else 
            {
                var list = await queryable.Where(i => i.UserId == uid && i.OfferId == cart.OfferId).ToListAsync();

                await _CartRepository.DeleteManyAsync(list, autoSave: true);
            }

        }
        public async Task<List<CartDto>> GetListAsync()
        {
            var uid = CurrentUser.Id;
            var queryable = await _CartRepository.GetQueryableAsync();
            var carts = await queryable
                .Where(i => i.UserId == uid)
                .OrderBy(c => c.Id)
                .Include(c => c.Product)
                .Include(c => c.Offer)
                .ToListAsync();

            var dtos = ObjectMapper.Map<List<Cart>, List<CartDto>>(carts);

            var priced = new HashSet<int>();
            foreach (var d in dtos)
            {
                if (d.OfferId == null)
                {
                    d.LineTotal = d.ProductPrice * d.Quantity;
                }
                else if (priced.Add(d.OfferId.Value))
                {
                    d.LineTotal = (d.OfferPrice ?? 0) * d.Quantity;
                }
                else
                {
                    d.LineTotal = 0;
                }
            }

            return dtos;
        }
    }
}
