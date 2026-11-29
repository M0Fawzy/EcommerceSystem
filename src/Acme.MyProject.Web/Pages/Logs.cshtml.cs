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
    public class LogsModel : PageModel
    {
        private readonly ILogsAppService _logsAppService;
        public LogsModel(ILogsAppService logsAppService) { _logsAppService = logsAppService; }

        public void OnGet() { }

        public async Task<IActionResult> OnGetDataAsync(int pagenumber = 1, int pagesize = 10)
        {
            var (page, size) = PagedJson.Normalize(pagenumber, pagesize);
            var result = await _logsAppService.GetListAsync(new PagedAndSortedResultRequestDto
            {
                SkipCount = (page - 1) * size,
                MaxResultCount = size
            });
            var items = result.Items.Select(l => new
            {
                id = l.Id,
                username = l.Username,
                executionTime = l.ExecutionTime.ToString("g"),
                httpMethod = l.HttpMethod,
                url = l.Url,
                httpStatusCode = l.HttpStatusCode
            });
            return PagedJson.Create(items, result.TotalCount, page, size);
        }
    }
}
