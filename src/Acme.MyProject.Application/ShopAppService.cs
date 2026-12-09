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
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Users;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject
{
    
    public class ShopAppService : ApplicationService, IShopAppService
    {
        private readonly IRepository<Product, int> _ProductRepository;
        private readonly IRepository<Cart,int> _CartRepository;
        private readonly IRepository<Order, int> _OrderRepository;
        private readonly IRepository<OrderProduct,int> _OrderProductRepository;
        private readonly IRepository<Offer, int> _OfferRepository;
        private readonly IRepository<Question, int> _QuestionRepository;
        private readonly IRepository<ProductImage, int> _ProductImageRepository;
        private readonly IRepository<Answer, int> _AnswerRepository;
        private readonly IRepository<ProductFeedback, int> _ProductFeedbackRepository;
        private readonly ICartOwner _cartOwner;

        public ShopAppService(IRepository<Product, int> ProductRepository, IRepository<Cart,int> CartRepository, IRepository<Order, int> OrderRepository, IRepository<OrderProduct,int> OrderProductRepository, IRepository<Offer, int> OfferRepository, IRepository<Question, int> QuestionRepository, IRepository<ProductImage, int> ProductImageRepository, IRepository<Answer, int> AnswerRepository, IRepository<ProductFeedback, int> ProductFeedbackRepository, ICartOwner cartOwner) {
            _ProductRepository=ProductRepository;
            _CartRepository = CartRepository;
            _OrderRepository = OrderRepository;
            _OrderProductRepository=OrderProductRepository;
            _OfferRepository=OfferRepository;
            _QuestionRepository = QuestionRepository;
            _ProductImageRepository = ProductImageRepository;
            _AnswerRepository = AnswerRepository;
            _ProductFeedbackRepository = ProductFeedbackRepository;
            _cartOwner = cartOwner;
        }
        [AllowAnonymous]
        public async Task<int> AddCart(int id, int quantity)
        {
            //var uid=CurrentUser.Id;
            var queryablee = await _ProductRepository.GetQueryableAsync();
            var product = await queryablee.Include(p => p.Inventory).FirstOrDefaultAsync(i => i.Id == id);
            if (product == null)
            {
                throw new EntityNotFoundException(typeof(Product), id);
            }
            if (quantity <= 0)
            {
                throw new UserFriendlyException("Quantity must be at least 1");
            }
            if (product.Inventory == null)
            {
                throw new UserFriendlyException(product.Name+" is Out of stock");
            }
            if (quantity > product.Inventory.CurrentStock)
            {
                throw new UserFriendlyException(product.Name + " has only " + product.Inventory.CurrentStock + " Left");
            }



            //if (await _CartRepository.AnyAsync(u => u.UserId == uid && u.ProductId == id && u.OfferId == null)) {

            //    throw new UserFriendlyException("Product Already Added");
            //}
            //else
            //{
            //    await _CartRepository.InsertAsync(new Cart() { UserId = (Guid)uid, Quantity = quantity, ProductId = id },autoSave:true);
            //}
            //var queryable = await _CartRepository.GetQueryableAsync();
            //var count = await queryable.Where(u => u.UserId == uid).SumAsync(c => c.Quantity);
            //return (count);
            var uid = _cartOwner.GetOrCreateOwnerId();   // after the validations, so failed requests don't create a cookie
            if (await _CartRepository.AnyAsync(u => u.UserId == uid && u.ProductId == id && u.OfferId == null))
            {
                throw new UserFriendlyException("Product Already Added");
            }
            await _CartRepository.InsertAsync(new Cart() { UserId = uid, Quantity = quantity, ProductId = id }, autoSave: true);

            var queryable = await _CartRepository.GetQueryableAsync();
            var count = await queryable.Where(u => u.UserId == uid).SumAsync(c => c.Quantity);
            return count;
        }
        [Authorize]
        public async Task RateAsync(int questionId, int rating)
        {
            if (rating < 1 || rating > 5)
            {
                throw new UserFriendlyException("Rating must be between 1 and 5");
            }

            var questionQuery = await _QuestionRepository.GetQueryableAsync();
            var question = await questionQuery
                .FirstOrDefaultAsync(q => q.Id == questionId && q.Type == QuestionType.Rating);
            if (question == null)
            {
                throw new EntityNotFoundException(typeof(Question), questionId);
            }

            var uid = CurrentUser.Id;
            if (await _AnswerRepository.AnyAsync(a => a.QuestionId == questionId && a.UserId == uid))
            {
                throw new UserFriendlyException("You already rated this product");
            }

            await _AnswerRepository.InsertAsync(
                new Answer { UserId = (Guid)uid, QuestionId = questionId, RatingValue = rating },
                autoSave: true);
        }
        [AllowAnonymous]
        public async Task<int> AddOfferToCart(int offerId, int quantity)
        {
            //var uid = CurrentUser.Id;
            var queryable= await _OfferRepository.GetQueryableAsync();
            var offer = await queryable.Include(p => p.OfferProducts).ThenInclude(o => o.Product).ThenInclude(i => i.Inventory).FirstOrDefaultAsync(c=>c.Id==offerId);
            if(offer== null)
            {
                throw new EntityNotFoundException(typeof(Offer),offerId);
            }
            if (quantity <= 0)
            {
                throw new UserFriendlyException("Quantity must be at least 1");
            }

            if (!offer.OfferProducts.Any())
            {
                throw new UserFriendlyException("The Offer Has No Products");
            }
            foreach (var item in offer.OfferProducts)
            {
                
                if (item.Product.Inventory == null)
                {
                    throw new UserFriendlyException(item.Product.Name + " is Out of stock");
                }
                if (quantity > item.Product.Inventory.CurrentStock)
                {
                    throw new UserFriendlyException(item.Product.Name + " has only " + item.Product.Inventory.CurrentStock + " Left");
                }
            }
            //if (await _CartRepository.AnyAsync(u => u.UserId == uid && u.OfferId == offerId))
            //{

            //    throw new UserFriendlyException("Offer Already Added");
            //}
            //else
            //{
            //    foreach (var item in offer.OfferProducts)
            //    {



            //        await _CartRepository.InsertAsync(new Cart() { UserId = (Guid)uid, Quantity = quantity, OfferId = offerId, ProductId = item.ProductId }, autoSave: true);

            //    }
            //}

            //var queryablee = await _CartRepository.GetQueryableAsync();
            //var count = await queryablee.Where(u => u.UserId == uid).SumAsync(c => c.Quantity);
            //return (count);

            var uid = _cartOwner.GetOrCreateOwnerId();
            if (await _CartRepository.AnyAsync(u => u.UserId == uid && u.OfferId == offerId))
            {
                throw new UserFriendlyException("Offer Already Added");
            }
            foreach (var item in offer.OfferProducts)
            {
                await _CartRepository.InsertAsync(
                    new Cart() { UserId = uid, Quantity = quantity, OfferId = offerId, ProductId = item.ProductId },
                    autoSave: true);
            }

            var queryablee = await _CartRepository.GetQueryableAsync();
            var count = await queryablee.Where(u => u.UserId == uid).SumAsync(c => c.Quantity);
            return count;
        }
        [AllowAnonymous]
        public async Task<ProductDto> GetAsync(int id)
        {
            var queryable=await _ProductRepository.GetQueryableAsync();
            var product = await queryable.Include(p=>p.Inventory).FirstOrDefaultAsync(i=>i.Id==id);
            if (product == null)
            {
                throw new EntityNotFoundException(typeof(Product),id);
            }
            return ObjectMapper.Map<Product, ProductDto>(product);
        }
        [AllowAnonymous]
        public async Task<ProductDetailsDto> GetDetailsAsync(int id)
        {
            var queryable = await _ProductRepository.GetQueryableAsync();
            var product = await queryable
                .Include(p => p.Inventory)
                .Include(p => p.CategoryProducts).ThenInclude(cp => cp.Category).ThenInclude(c => c.Parent)
                .FirstOrDefaultAsync(p => p.Id == id);
            if (product == null)
            {
                throw new EntityNotFoundException(typeof(Product), id);
            }
            var imageQuery = await _ProductImageRepository.GetQueryableAsync();
            var imageIds = await imageQuery
                .Where(i => i.ProductId == id)
                .OrderBy(i => i.SortOrder)
                .Select(i => i.Id)
                .ToListAsync();
            var categories = product.CategoryProducts?.Select(cp => cp.Category).ToList() ?? new List<Category>();

            var questionQuery = await _QuestionRepository.GetQueryableAsync();
            var questions = await questionQuery
                .Where(q => q.ProductId == id)
                .Include(q => q.Answers).ThenInclude(a => a.QuestionOption)
                .ToListAsync();

            var ratings = questions
                .Where(q => q.Type == QuestionType.Rating && q.Answers != null)
                .SelectMany(q => q.Answers)
                .Where(a => a.RatingValue != null)
                .Select(a => a.RatingValue!.Value)
                .ToList();
            var ratingQuestion = questions.FirstOrDefault(q => q.Type == QuestionType.Rating);

            
            var dto = new ProductDetailsDto
            {
                Id = product.Id,
                Name = product.Name,
                Description = product.Description,
                Price = product.Price,
                CurrentStock = product.Inventory?.CurrentStock ?? 0,
                BrandName = categories.Where(c => c.Parent != null).Select(c => c.Parent!.Name).FirstOrDefault(),
                CategoryNames = categories.Select(c => c.Name ?? "").ToList(),
                RatingCount = ratings.Count,
                AverageRating = ratings.Count > 0 ? Math.Round(ratings.Average(), 1) : 0,
                HasPicture = product.Picture != null && product.Picture.Length > 0,
                ImageIds = imageIds,
                RatingQuestionId = ratingQuestion?.Id,
                MyRating = ratingQuestion?.Answers?.FirstOrDefault(a => a.UserId == CurrentUser.Id)?.RatingValue
            };
            var feedbackQuery = await _ProductFeedbackRepository.GetQueryableAsync();
            dto.Feedbacks = await feedbackQuery
                .Where(f => f.ProductId == id)
                .OrderByDescending(f => f.Date)
                .Take(50)
                .Select(f => new FeedbackDto
                {
                    UserName = f.User.UserName,
                    Text = f.Text,
                    Date = f.Date
                })
                .ToListAsync();
            foreach (var q in questions)
            {
                var texts = new List<string>();
                foreach (var a in q.Answers ?? new List<Answer>())
                {
                    if (q.Type == QuestionType.Text && !string.IsNullOrWhiteSpace(a.AnswerText))
                        texts.Add(a.AnswerText);
                    else if (q.Type == QuestionType.MCQ && a.QuestionOption != null)
                        texts.Add(a.QuestionOption.OptionText);
                    else if (q.Type == QuestionType.Rating && a.RatingValue != null)
                        texts.Add(a.RatingValue + " / 5");
                }
                dto.Questions.Add(new QuestionDetailsDto { QuestionText = q.QuestionText, Answers = texts });
            }

            return dto;
        }
        [Authorize]
        public async Task AddFeedbackAsync(int productId, string text)
        {
            text = text?.Trim();
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new UserFriendlyException("Feedback cannot be empty");
            }
            if (text.Length > ProductFeedbackConsts.MaxTextLength)
            {
                throw new UserFriendlyException(
                    $"Feedback must be at most {ProductFeedbackConsts.MaxTextLength} characters");
            }
            if (!await _ProductRepository.AnyAsync(p => p.Id == productId))
            {
                throw new EntityNotFoundException(typeof(Product), productId);
            }

            await _ProductFeedbackRepository.InsertAsync(new ProductFeedback
            {
                ProductId = productId,
                UserId = (Guid)CurrentUser.Id,
                Text = text,
                Date = DateTime.Now
            }, autoSave: true);
        }
        [AllowAnonymous]
        public async Task<PagedResultDto<ProductDto>> GetListAsync(GetProductListDto input)
        {
            var queryable = await _ProductRepository.GetQueryableAsync();
            IQueryable<Product> query = queryable;

            if (!string.IsNullOrEmpty(input.SearchString))
            {
                query = query.Where(p => p.Name.Contains(input.SearchString));
            }
            if (input.FilterString != null)
            {
                query = query.Where(p => p.CategoryProducts.Any(cp =>
                    cp.Category.Id == input.FilterString || cp.Category.ParentId == input.FilterString));
            }

            var totalCount = await query.CountAsync();      // count before the includes, so it stays cheap
            var products = await query
                .Include(p => p.CategoryProducts).ThenInclude(c => c.Category)
                .Include(p => p.Inventory)
                .OrderBy(p => p.Id)                          // stable order, so pages don't shuffle
                .Skip(input.SkipCount).Take(input.MaxResultCount)
                .ToListAsync();

            var dtos = ObjectMapper.Map<List<Product>, List<ProductDto>>(products);

            // ratings for the products on this page only: one query, not one per product
            var productIds = products.Select(p => p.Id).ToList();
            var answerQuery = await _AnswerRepository.GetQueryableAsync();
            var stats = await answerQuery
                .Where(a => a.RatingValue != null
                         && a.Question.Type == QuestionType.Rating
                         && productIds.Contains(a.Question.ProductId))
                .GroupBy(a => a.Question.ProductId)
                .Select(g => new
                {
                    ProductId = g.Key,
                    Count = g.Count(),
                    Average = g.Average(a => a.RatingValue)
                })
                .ToListAsync();

            foreach (var dto in dtos)
            {
                var s = stats.FirstOrDefault(x => x.ProductId == dto.Id);
                if (s != null)
                {
                    dto.RatingCount = s.Count;
                    dto.AverageRating = Math.Round(s.Average ?? 0, 1);   // one decimal, like the details page
                }
            }

            return new PagedResultDto<ProductDto>(totalCount, dtos);
        }
        [AllowAnonymous]
        public async Task<int> SetCartQuantityAsync(int productid, int quantity)
        {
            //var uid = CurrentUser.Id;
            var uid = _cartOwner.GetOwnerId() ?? Guid.Empty;
            var queryable=await _CartRepository.GetQueryableAsync();
            var cart = await queryable.Where(u=>u.UserId==uid).Include(p => p.Product).ThenInclude(s => s.Inventory).FirstOrDefaultAsync(i => i.ProductId == productid && i.OfferId==null);
            if (cart == null)
            {
                throw new EntityNotFoundException(typeof(Cart));
            }
            if (quantity <= 0)
            {
                await _CartRepository.DeleteAsync(cart,autoSave:true);
                
            }   
            else
            {
                if (cart.Product.Inventory == null)
                {
                    throw new UserFriendlyException(cart.Product.Name + " is Out of stock");
                }
                var others = await queryable.Where(u => u.UserId == uid && u.ProductId==productid && u.Id != cart.Id).SumAsync(c => c.Quantity);
                var total = others + quantity;
                var msg = cart.Product.Inventory.CurrentStock - others;
                if (total > cart.Product.Inventory.CurrentStock)
                {
                    throw new UserFriendlyException(cart.Product.Name+": "+"U Can Add At Most " + msg);
                }
                cart.Quantity = quantity;
                await _CartRepository.UpdateAsync(cart,autoSave:true);
                
            }
            var count = await queryable.Where(u => u.UserId == uid).SumAsync(c => c.Quantity);
            return count;
        }
    }
}
