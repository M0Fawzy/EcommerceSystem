using Acme.MyProject;
using Acme.MyProject.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Uow;

namespace Acme.MyProject.Web.Pages.Products
{
    [Authorize(Roles = "admin")]
    public class ProductModel : PageModel
    {
        private readonly IProductAppService _productAppService;
        private readonly ICategoryAppService _categoryAppService;
        private readonly IUnitOfWorkManager _unitOfWorkManager;
        private readonly IOfferAppService _offerAppService;


        public ProductModel(IProductAppService productAppService, ICategoryAppService categoryAppService, IUnitOfWorkManager unitOfWorkManager, IOfferAppService offerAppService)
        {
            _productAppService = productAppService;
            _categoryAppService = categoryAppService;
            _unitOfWorkManager = unitOfWorkManager;
            _offerAppService = offerAppService;
        }

        public PagedResultDto<ProductDto> Products { get; set; }
        public List<SelectListItem> CategoryList { get; set; }
        public List<SelectListItem> OfferList { get; set; }


        public int CurrentPage { get; set; }
        public int PageSize { get; set; }
        public int TotalPages { get; set; }

        public async Task<IActionResult> OnGetAsync(string searchString, int? filterString, int pagenumber = 1, int pagesize = 3)
        {
            await PopulateCategoryListAsync(filterString);
            await PopulateOfferListAsync();

            CurrentPage = pagenumber;
            PageSize = pagesize;

            Products = await _productAppService.GetListAsync(new GetProductListDto
            {
                SearchString = searchString,
                FilterString = filterString,
                SkipCount = (pagenumber - 1) * pagesize,
                MaxResultCount = pagesize
            });
            TotalPages = (int)Math.Ceiling(Products.TotalCount / (double)pagesize);

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                var jsonItems = Products.Items.Select(p => new
                {
                    p.Id,
                    p.Name,
                    p.Description,
                    p.Price,
                    HasPicture = p.Picture != null && p.Picture.Length > 0,
                    CategoryNames = p.CategoryNames ?? new List<string>(),
                    CategoryIds = p.CategoryIds ?? new List<int>(),
                    OfferNames = p.OfferNames ?? new List<string>(),
                    OfferIds = p.OfferIds ?? new List<int>(),
                    ImageIds = p.ImageIds ?? new List<int>()
                });
                return new JsonResult(new { items = jsonItems, totalPages = TotalPages, pageNumber = pagenumber });
            }

            return Page();
        }

        private async Task PopulateCategoryListAsync(int? SelectedId)
        {
            var categories = await _categoryAppService.GetListAsync(new PagedAndSortedResultRequestDto { MaxResultCount = 1000 });
            CategoryList = categories.Items.Select(c => new SelectListItem { Text = c.Name, Value = c.Id.ToString() , Selected=c.Id==SelectedId }).ToList();
        }
        private async Task PopulateOfferListAsync()
        {
            var offers = await _offerAppService.GetListAsync();
            OfferList = offers.Select(c => new SelectListItem { Text = c.Name, Value = c.Id.ToString() }).ToList();
        }
        public async Task<IActionResult> OnPostCreateAsync(CreateEditProductDto input, IFormFile? iconFile)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { message = "Please fix the highlighted fields." });

            if (iconFile != null && iconFile.Length > 0)
            {
                var bytes = SaveIcon(iconFile, out var error, out var contentType);
                if (error != null) return BadRequest(new { message = error });
                input.Picture = bytes;
                input.PictureContentType = contentType;
            }

            await _productAppService.CreateAsync(input);
            await _unitOfWorkManager.Current.CompleteAsync();
            return new JsonResult(new { success = true });
        }

        public async Task<IActionResult> OnPostEditAsync([FromQuery] int id, CreateEditProductDto input,
    IFormFile? iconFile, List<IFormFile>? galleryFiles)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { message = "Please fix the highlighted fields." });

            if (iconFile != null && iconFile.Length > 0)
            {
                var bytes = SaveIcon(iconFile, out var error, out var contentType);
                if (error != null) return BadRequest(new { message = error });
                input.Picture = bytes;
                input.PictureContentType = contentType;
            }

            var gallery = new List<(byte[] Bytes, string? ContentType)>();
            if (galleryFiles != null)
            {
                foreach (var file in galleryFiles.Where(f => f.Length > 0))
                {
                    if (file.Length > ProductImageConsts.MaxImageBytes)
                    {
                        return BadRequest(new { message = $"{file.FileName} is larger than {ProductImageConsts.MaxImageBytes / (1024 * 1024)} MB" });
                    }
                    var bytes = SaveIcon(file, out var error, out var contentType);
                    if (error != null) return BadRequest(new { message = error });
                    gallery.Add((bytes!, contentType));
                }
            }

            // Images first: if the limit is exceeded, the product edit is not applied either
            await _productAppService.AddImagesAsync(id, gallery);
            await _productAppService.UpdateAsync(id, input);
            await _unitOfWorkManager.Current.CompleteAsync();
            return new JsonResult(new { success = true });
        }

        public async Task<IActionResult> OnPostDeleteImageAsync([FromQuery] int id)
        {
            await _productAppService.DeleteImageAsync(id);
            return new JsonResult(new { success = true });
        }

        public async Task<IActionResult> OnPostDeleteAsync([FromQuery] int id)
        {
            await _productAppService.DeleteAsync(id);
            await _unitOfWorkManager.Current.CompleteAsync();
            return new JsonResult(new { success = true });
        }
        
        private byte[]? SaveIcon(IFormFile iconFile, out string? error, out string? contentType)
        {
            error = null;
            contentType = null;

            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };
            var extension = Path.GetExtension(iconFile.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(extension))
            {
                error = "Only image files (.jpg, .jpeg, .png, .gif) are allowed.";
                return null;
            }

            using (var memoryStream = new MemoryStream())
            {
                iconFile.CopyTo(memoryStream);
                contentType = iconFile.ContentType;
                return memoryStream.ToArray();
            }
        }
    }
}