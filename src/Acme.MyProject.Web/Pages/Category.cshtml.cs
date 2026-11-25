using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Uow;

namespace Acme.MyProject.Web.Pages
{
    [Authorize(Roles = "admin")]
    public class CategoryModel : PageModel
    {
        private readonly ICategoryAppService _categoryAppService;
        private readonly IUnitOfWorkManager _unitOfWorkManager;

        public CategoryModel(ICategoryAppService categoryAppService, IUnitOfWorkManager unitOfWorkManager)
        {
            _categoryAppService = categoryAppService;
            _unitOfWorkManager = unitOfWorkManager;
        }
        public PagedResultDto<CategoryDto> Categories { get; set; }
        public List<SelectListItem> CategoryList { get; set; }

        public int CurrentPage { get; set; }
        public int PageSize { get; set; }
        public int TotalPages { get; set; }

        public async Task<IActionResult> OnGetAsync(int pagenumber = 1, int pagesize = 3)
        {
            await PopulateCategoryListAsync();

            CurrentPage = pagenumber;
            PageSize = pagesize;

            Categories = await _categoryAppService.GetListAsync(new PagedAndSortedResultRequestDto
            {
                SkipCount = (pagenumber - 1) * pagesize,
                MaxResultCount = pagesize
            });

            TotalPages = (int)Math.Ceiling(Categories.TotalCount / (double)pagesize);

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                var jsonItems = Categories.Items.Select(c => new
                {
                    c.Id,
                    c.Name,
                    c.ParentId,
                    ParentName = c.ParentName ?? ""
                });
                return new JsonResult(new { items = jsonItems, totalPages = TotalPages, pageNumber = pagenumber });
            }

            return Page();
        }
        private async Task PopulateCategoryListAsync()
        {
            var categories = await _categoryAppService.GetListAsync(new PagedAndSortedResultRequestDto { MaxResultCount = 1000 });
            CategoryList = categories.Items.Select(c => new SelectListItem { Text = c.Name, Value = c.Id.ToString() }).ToList();
        }
        public async Task <IActionResult> OnPostCreateAsync(CreateEditCategoryDto input)
        {
            
            
                if (!ModelState.IsValid)
                    return BadRequest(new { message = "Please fix the highlighted fields." });

                await _categoryAppService.CreateAsync(input);
                await _unitOfWorkManager.Current.CompleteAsync();
                return new JsonResult(new { success = true });
            
          
        }
        public async Task <IActionResult> OnPostEditAsync([FromQuery]int id, CreateEditCategoryDto input)
        {
           await _categoryAppService.UpdateAsync(id, input);
            await _unitOfWorkManager.Current.CompleteAsync();

            return new JsonResult(new {success=true});
        }
        public async Task <IActionResult> OnPostDeleteAsync([FromQuery]int id)
        {
            await _categoryAppService.DeleteAsync(id);
                            await _unitOfWorkManager.Current.CompleteAsync();

            return new JsonResult(new {success=true});
        }
    }
}
