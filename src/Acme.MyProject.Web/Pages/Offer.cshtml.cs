using Acme.MyProject.Entities;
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

namespace Acme.MyProject.Web.Pages
{
    public class OfferModel : PageModel
    {
        private readonly IOfferAppService _offerAppService;
        private readonly IUnitOfWorkManager _unitOfWorkManager;

        public OfferModel(IOfferAppService offerAppService, IUnitOfWorkManager unitOfWorkManager)
        {
            _offerAppService = offerAppService;
            _unitOfWorkManager = unitOfWorkManager;
        }
        public List<OfferDto> Offers { get; set; }

        

        public async Task OnGetAsync()
        {

            Offers = await _offerAppService.GetListAsync();
            
            
        }
       
        public async Task<IActionResult> OnPostCreateAsync(CreateEditOfferDto input,IFormFile? iconFile)
        {
            if (iconFile != null && iconFile.Length > 0)
            {
                var bytes = SaveIcon(iconFile, out var error, out var contentType);
                if (error != null) return BadRequest(new { message = error });
                input.Picture = bytes;
                input.PictureContentType = contentType;
            }

            await _offerAppService.CreateAsync(input);
            await _unitOfWorkManager.Current.CompleteAsync();
            return new JsonResult(new { success = true }); 

        }
        public async Task<IActionResult> OnPostEditAsync([FromQuery] int id, CreateEditOfferDto input, IFormFile? iconFile)
        {
            if (iconFile != null && iconFile.Length > 0)
            {
                var bytes = SaveIcon(iconFile, out var error, out var contentType);
                if (error != null) return BadRequest(new { message = error });
                input.Picture = bytes;
                input.PictureContentType = contentType;
            }
            await _offerAppService.UpdateAsync(id, input);
            await _unitOfWorkManager.Current.CompleteAsync();

            return new JsonResult(new { success = true });
        }
        public async Task<IActionResult> OnPostDeleteAsync([FromQuery] int id)
        {
            await _offerAppService.DeleteAsync(id);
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
