using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Uow;

namespace Acme.MyProject.Web.Pages
{
    [Authorize(Roles = "admin")]
    public class QuestionModel : PageModel
    {
        private readonly IQuestionAppService _questionAppService;
        private readonly IProductAppService _productAppService;
        private readonly IUnitOfWorkManager _unitOfWorkManager;
        public QuestionModel(IQuestionAppService questionAppService, IUnitOfWorkManager unitOfWorkManager, IProductAppService productAppService)
        {
            _questionAppService = questionAppService;
            _unitOfWorkManager = unitOfWorkManager;
            _productAppService = productAppService;
        }
        public List<QuestionDto> Questions { get; set; }
        public List<SelectListItem> ProductList { get; set; }
        private async Task PopulateProductListAsync()
        {
            var products = await _productAppService.GetListAsync();
            ProductList = products.Select(c => new SelectListItem { Text = c.Name, Value = c.Id.ToString() }).ToList();
        }
        public async Task OnGetAsync()
        {
            await PopulateProductListAsync();
            Questions =await _questionAppService.GetListAsync();
        }
        public async Task<IActionResult> OnPostAddQuestionAsync(CreateEditQuestionDto input) {
           await PopulateProductListAsync();
           await _questionAppService.AddQuestion(input);
            
            return RedirectToPage();
        }
    }
}
