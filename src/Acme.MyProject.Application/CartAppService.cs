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
    
    public class CartAppService : ApplicationService, ICartAppService
    {
        private readonly IRepository<Cart,int> _CartRepository;
        private readonly StockMovementRecorder _stockMovementRecorder;
        private readonly WalletRecorder _walletRecorder;
        private readonly IRepository<Order, int> _OrderRepository;
        private readonly IRepository<OrderProduct,int> _OrderProductRepository;
        private readonly IRepository<Inventory, int> _inventoryRepository;
        private readonly ICartOwner _cartOwner;
        private readonly JournalPoster _journalPoster;


        public CartAppService( IRepository<Cart,int> CartRepository, IRepository<Order, int> OrderRepository, IRepository<OrderProduct,int> OrderProductRepository, IRepository<Inventory, int> inventoryRepository, StockMovementRecorder stockMovementRecorder, WalletRecorder walletRecorder , ICartOwner cartOwner, JournalPoster journalPoster)
        {
            _CartRepository=CartRepository;
            _OrderRepository = OrderRepository;
            _OrderProductRepository = OrderProductRepository;
            _inventoryRepository = inventoryRepository;
            _stockMovementRecorder = stockMovementRecorder;
            _walletRecorder= walletRecorder;
            _cartOwner = cartOwner;
            _journalPoster = journalPoster;
        }
        [Authorize]
        public async Task MergeGuestCartAsync()
        {
            var guestId = _cartOwner.GetGuestId();
            var userId = CurrentUser.Id;
            if (guestId == null || userId == null)
            {
                return;
            }

            var queryable = await _CartRepository.GetQueryableAsync();
            var rows = await queryable
                .Where(c => c.UserId == guestId.Value || c.UserId == userId.Value)
                .Include(c => c.Product).ThenInclude(p => p.Inventory)
                .ToListAsync();

            var mine = rows.Where(c => c.UserId == userId.Value).ToList();
            var guest = rows.Where(c => c.UserId == guestId.Value).ToList();

            var toUpdate = new List<Cart>();
            var toDelete = new List<Cart>();

            foreach (var g in guest)
            {
                if (g.OfferId != null)
                {
                    // bundle: keep the user's copy if they already have it, otherwise move all its rows over
                    if (mine.Any(m => m.OfferId == g.OfferId))
                    {
                        toDelete.Add(g);
                    }
                    else
                    {
                        g.UserId = userId.Value;
                        toUpdate.Add(g);
                    }
                    continue;
                }

                var stock = g.Product.Inventory?.CurrentStock ?? 0;
                var existing = mine.FirstOrDefault(m => m.ProductId == g.ProductId && m.OfferId == null);
                if (existing != null)
                {
                    // same product in both carts: add quantities, capped at stock, never below what the user had
                    existing.Quantity = Math.Max(existing.Quantity, Math.Min(existing.Quantity + g.Quantity, stock));
                    toUpdate.Add(existing);
                    toDelete.Add(g);
                }
                else if (stock <= 0)
                {
                    toDelete.Add(g);
                }
                else
                {
                    g.Quantity = Math.Min(g.Quantity, stock);
                    g.UserId = userId.Value;
                    toUpdate.Add(g);
                }
            }

            if (toUpdate.Any())
            {
                await _CartRepository.UpdateManyAsync(toUpdate.Distinct().ToList(), autoSave: true);
            }
            if (toDelete.Any())
            {
                await _CartRepository.DeleteManyAsync(toDelete, autoSave: true);
            }
            _cartOwner.ClearGuestId();
        }

        [Authorize]
        public async Task Checkout(string Name, string Address, string Payment, string MapLink, string PhoneNumber)
        {
            var uid = CurrentUser.Id;
            var queryable = await _CartRepository.GetQueryableAsync();
            var cart = await queryable.Where(i => i.UserId == uid).OrderBy(c => c.Id)
                .Include(c => c.Product).ThenInclude(s => s.Inventory).Include(c => c.Offer).ToListAsync();

            if (!cart.Any())
            {
                throw new EntityNotFoundException(typeof(Cart));
            }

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

            // price every row once, so the total and the saved order lines always agree
            var pricedOffers = new HashSet<int>();
            var lines = cart.Select(item =>
            {
                int price = item.Product.Price;
                if (item.OfferId != null)
                {
                    price = pricedOffers.Add(item.OfferId.Value) ? item.Offer.Price : 0;
                }
                return new { Item = item, Price = price };
            }).ToList();
            var total = lines.Sum(l => l.Price * l.Item.Quantity);

            var payWithWallet = Payment == "wallet";
            if (payWithWallet && await _walletRecorder.GetBalanceAsync(uid.Value) < total)
            {
                throw new UserFriendlyException("Your wallet balance is not enough");
            }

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
            await _OrderRepository.InsertAsync(o, autoSave: true);

            foreach (var line in lines)
            {
                await _OrderProductRepository.InsertAsync(new OrderProduct
                {
                    price = line.Price,
                    quantity = line.Item.Quantity,
                    ProductId = line.Item.ProductId,
                    OfferId = line.Item.OfferId,
                    OrderId = o.Id
                }, autoSave: true);
            }

            if (payWithWallet && total > 0)
            {
                await _walletRecorder.DebitAsync(uid.Value, total, WalletTransactionType.Payment, o.Id);
                await _journalPoster.PostCheckoutAsync(o.Id);
            }

            await _CartRepository.DeleteManyAsync(cart, autoSave: true);
        }
        [AllowAnonymous]
        public async Task<CartDto> GetAsync(int id)
        {
            var uid = _cartOwner.GetOwnerId() ?? Guid.Empty;
            var queryable = await _CartRepository.GetQueryableAsync();
            var cart = await queryable.Where(i => i.UserId == uid).Include(c => c.Product).Include(c => c.Offer).FirstOrDefaultAsync(p=>p.ProductId==id);
            if (cart == null)
            {
                throw new EntityNotFoundException(typeof(Cart));
            }
            return ObjectMapper.Map<Cart, CartDto>(cart);
        }
        [AllowAnonymous]
        public async Task DeleteAsync(int id)
        {
            var uid = _cartOwner.GetOwnerId() ?? Guid.Empty;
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
        [AllowAnonymous]
        public async Task<List<CartDto>> GetListAsync()
        {
            var uid = _cartOwner.GetOwnerId() ?? Guid.Empty;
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
