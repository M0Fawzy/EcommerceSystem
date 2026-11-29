using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;

namespace Acme.MyProject.Web.Pages
{
    [Authorize(Roles = "admin")]
    public class EntityChangesModel : PageModel
    {
        private readonly IEntityChangesAppService _entityChangesAppService;
        public EntityChangesModel(IEntityChangesAppService entityChangesAppService) { _entityChangesAppService = entityChangesAppService; }

        public void OnGet() { }

        public async Task<IActionResult> OnGetDataAsync(int pagenumber = 1, int pagesize = 10)
        {
            var (page, size) = PagedJson.Normalize(pagenumber, pagesize);
            var result = await _entityChangesAppService.GetListAsync(new PagedAndSortedResultRequestDto
            {
                SkipCount = (page - 1) * size,
                MaxResultCount = size
            });
            var items = result.Items.Select(c => new
            {
                id = c.Id,
                changeTime = c.ChangeTime.ToString("g"),
                entityTypeFullName = c.EntityTypeFullName
            });
            return PagedJson.Create(items, result.TotalCount, page, size);
        }
    }
}
