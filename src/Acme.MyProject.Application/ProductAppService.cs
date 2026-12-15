using Acme.MyProject.Entities;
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
    public class ProductAppService : ApplicationService, IProductAppService
    {
        private readonly IRepository<Product, int> _productRepository;
        private readonly StockMovementRecorder _stockMovementRecorder;
        private readonly CostLayerRecorder _costLayerRecorder;

        private readonly IRepository<CategoryProduct> _categoryProductRepository;
        private readonly IRepository<Inventory, int> _inventoryRepository;
        private readonly IRepository<OfferProduct> _offerProductRepository;
        private readonly IRepository<ProductImage,int> _productImageRepository; 

        public ProductAppService(
            IRepository<Product, int> productRepository,
            IRepository<CategoryProduct> categoryProductRepository,
            IRepository<Inventory, int> inventoryRepository,
            IRepository<OfferProduct> offerProductRepository,
            IRepository<ProductImage, int> productImageRepository,
            StockMovementRecorder stockMovementRecorder,
            CostLayerRecorder costLayerRecorder)
        {
            _productRepository = productRepository;
            _categoryProductRepository = categoryProductRepository;
            _inventoryRepository = inventoryRepository;
            _offerProductRepository = offerProductRepository;
            _productImageRepository = productImageRepository;
            _stockMovementRecorder = stockMovementRecorder;
            _costLayerRecorder = costLayerRecorder;
        }

        public async Task AddImagesAsync(int productId, List<(byte[] Bytes, string? ContentType)> images)
        {
            // Nothing to add
            if (images == null || images.Count == 0)
            {
                return;
            }

            // Validate every file first, so a bad one means nothing is saved
            foreach (var item in images)
            {
                if (item.Bytes == null || item.Bytes.Length == 0)
                {
                    throw new UserFriendlyException("One of the selected files is empty");
                }
                if (item.Bytes.Length > ProductImageConsts.MaxImageBytes)
                {
                    throw new UserFriendlyException(
                        $"Each image must be smaller than {ProductImageConsts.MaxImageBytes / (1024 * 1024)} MB");
                }
            }

            if (!await _productRepository.AnyAsync(p => p.Id == productId))
            {
                throw new EntityNotFoundException(typeof(Product), productId);
            }

            // Limit per product
            var count = await _productImageRepository.CountAsync(i => i.ProductId == productId);
            var freeSlots = ProductImageConsts.MaxImagesPerProduct - count;
            if (images.Count > freeSlots)
            {
                throw new UserFriendlyException(freeSlots <= 0
                    ? $"This product already has the maximum of {ProductImageConsts.MaxImagesPerProduct} images"
                    : $"Only {freeSlots} more image(s) can be added to this product");
            }

            // Next sort order = highest existing + 1 (or 0 when there are none)
            var queryable = await _productImageRepository.GetQueryableAsync();
            var highest = await queryable
                .Where(i => i.ProductId == productId)
                .Select(i => (int?)i.SortOrder)
                .MaxAsync();
            var next = (highest ?? -1) + 1;

            foreach (var item in images)
            {
                await _productImageRepository.InsertAsync(new ProductImage
                {
                    ProductId = productId,
                    Picture = item.Bytes,
                    PictureContentType = item.ContentType,
                    SortOrder = next++
                }, autoSave: true);
            }
        }

        public async Task<ProductDto> CreateAsync(CreateEditProductDto input)
        {
            int? warehouseId = null;
            if (input.Quantity > 0)
            {
                warehouseId = await _stockMovementRecorder.GetDefaultWarehouseIdAsync();
            }
            var product = ObjectMapper.Map<CreateEditProductDto, Product>(input);
            await _productRepository.InsertAsync(product, autoSave: true);
            if (input.CategoryIds != null)
            {
                foreach (var categoryProduct in input.CategoryIds)
                {
                    await _categoryProductRepository.InsertAsync(new CategoryProduct() { ProductId = product.Id, CategoryId = categoryProduct }, autoSave: true);
                }
            }
            if (input.OfferIds != null)
            {
                foreach (var offerProduct in input.OfferIds)
                {
                    await _offerProductRepository.InsertAsync(new OfferProduct() { ProductId = product.Id, OfferId = offerProduct }, autoSave: true);
                }
            }
            await _inventoryRepository.InsertAsync(new Inventory() { ProductId = product.Id, Stock = input.Quantity, CurrentStock = input.Quantity }, autoSave: true);
            if (input.Quantity > 0)
            {
                await _stockMovementRecorder.RecordOpeningAsync(product.Id, warehouseId!.Value, input.Quantity);
                await _costLayerRecorder.AddAsync(product.Id, input.Quantity,CostLayerRecorder.OpeningCostFor(product.Price),CostLayerSource.Opening);
            }

            var queryable = await _productRepository.GetQueryableAsync();
            var createdProduct = await queryable
                .Include(p => p.CategoryProducts!)
                .ThenInclude(cp => cp.Category).Include(p => p.Inventory).Include(op=>op.OfferProducts).ThenInclude(o=>o.Offer)
                .FirstAsync(p => p.Id == product.Id);
            return ObjectMapper.Map<Product, ProductDto>(createdProduct);
        }

        public async Task DeleteAsync(int id)
        {
            await _productRepository.DeleteAsync(id);

        }

        public async Task DeleteImageAsync(int imageId)
        {
            var queryable=await _productImageRepository.GetQueryableAsync();
            var image= await queryable.FirstOrDefaultAsync(i=>i.Id==imageId);
            if (image == null)
            {
                throw new EntityNotFoundException(typeof(ProductImage),imageId);
            }
                await _productImageRepository.DeleteAsync(image, autoSave: true);
            
        }

        public async Task<ProductDto> GetAsync(int id)
        {
            var queryable =await _productRepository.GetQueryableAsync();
            var product = await queryable
                .Include(p => p.CategoryProducts!)
                .ThenInclude(cp => cp.Category).Include(p => p.Inventory).Include(op => op.OfferProducts).ThenInclude(o => o.Offer)
                .FirstOrDefaultAsync(p => p.Id == id);
            if (product == null)
            {
                throw new EntityNotFoundException(typeof(Product), id);
            }
            return ObjectMapper.Map<Product, ProductDto>(product);

        }
        

        public async Task<PagedResultDto<ProductDto>> GetListAsync(GetProductListDto input)
        {
            var queryable = await _productRepository.GetQueryableAsync();

            IQueryable<Product> query = queryable
    .Include(p => p.CategoryProducts!)
    .ThenInclude(cp => cp.Category)
            .Include(p => p.Inventory).Include(op => op.OfferProducts).ThenInclude(o => o.Offer);

            if (!string.IsNullOrEmpty(input.SearchString))
            {
                query = query.Where(p => p.Name.Contains(input.SearchString));
            }

            if (input.FilterString != null)
            {
                query = query.Where(p => p.CategoryProducts.Any(cp => cp.Category.Id == input.FilterString));
            }

            var totalCount = await query.CountAsync();

            var products = await query
                .Skip(input.SkipCount)
                .Take(input.MaxResultCount)
                .ToListAsync();

            var productDtos = ObjectMapper.Map<List<Product>, List<ProductDto>>(products);
            var productIds = products.Select(p => p.Id).ToList();
            var imageQuery = await _productImageRepository.GetQueryableAsync();
            var imageRows = await imageQuery
                .Where(i => productIds.Contains(i.ProductId))
                .OrderBy(i => i.SortOrder)
                .Select(i => new { i.ProductId, i.Id })
                .ToListAsync();

            foreach (var dto in productDtos)
            {
                dto.ImageIds = imageRows.Where(r => r.ProductId == dto.Id).Select(r => r.Id).ToList();
            }

            return new PagedResultDto<ProductDto>(totalCount, productDtos);
        }

        public async Task<List<ProductDto>> GetListAsync()
        {
            var queryable=await _productRepository.GetQueryableAsync();
            var products=await queryable.Include(p => p.CategoryProducts).ThenInclude(cp => cp.Category).Include(p => p.Inventory).Include(op => op.OfferProducts).ThenInclude(o => o.Offer).ToListAsync();
            return ObjectMapper.Map<List<Product>,List<ProductDto>>(products);
        }

        public async Task UpdateAsync(int id, CreateEditProductDto input)
        {
            var queryable = await _productRepository.GetQueryableAsync();
            var product = await queryable
                .Include(p => p.CategoryProducts!).Include(op => op.OfferProducts)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null)
            {
                throw new EntityNotFoundException(typeof(Product), id);
            }

            var existingPicture = product.Picture;
            var existingContentType = product.PictureContentType;

            ObjectMapper.Map(input, product);

            if (input.Picture == null)
            {
                product.Picture = existingPicture;
                product.PictureContentType = existingContentType;
            }

            await _productRepository.UpdateAsync(product, autoSave: true);

            if (input.CategoryIds != null)
            {
                var currentIds = product.CategoryProducts.Select(cp => cp.CategoryId).ToList();
                var newIds = input.CategoryIds;

                var toRemove = product.CategoryProducts.Where(cp => !newIds.Contains(cp.CategoryId)).ToList();
                var toAdd = newIds.Where(cid => !currentIds.Contains(cid)).ToList();

                await _categoryProductRepository.DeleteManyAsync(toRemove, autoSave: true);
                foreach (var cat in toAdd)
                {
                    await _categoryProductRepository.InsertAsync(new CategoryProduct() { ProductId = product.Id, CategoryId = cat }, autoSave: true);
                }
            }
            if (input.OfferIds != null)
            {
                var currentIds = product.OfferProducts.Select(cp => cp.OfferId).ToList();
                var newIds = input.OfferIds;

                var toRemove = product.OfferProducts.Where(cp => !newIds.Contains(cp.OfferId)).ToList();
                var toAdd = newIds.Where(cid => !currentIds.Contains(cid)).ToList();

                await _offerProductRepository.DeleteManyAsync(toRemove, autoSave: true);
                foreach (var cat in toAdd)
                {
                    await _offerProductRepository.InsertAsync(new OfferProduct() { ProductId = product.Id, OfferId = cat }, autoSave: true);
                }
            }
        }

    }
}
