using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Acme.MyProject.Web.Pages
{
    [Authorize(Roles = "admin")]

    public class LogsModel : PageModel
    {
        private readonly ILogsAppService _logsAppService;
        public LogsModel(ILogsAppService logsAppService) {
            _logsAppService = logsAppService;
        }
        public List<LogsDto> Logs { get; set; }
        public async Task OnGetAsync()
        {
            Logs=await _logsAppService.GetListAsync();
        }
    }
}
