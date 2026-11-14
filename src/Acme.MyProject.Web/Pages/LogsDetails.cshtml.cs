using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System;
using System.Threading.Tasks;

namespace Acme.MyProject.Web.Pages
{
    [Authorize(Roles = "admin")]
    public class LogsDetailsModel : PageModel
    {
        private readonly ILogsAppService _logsAppService;

        public LogsDetailsModel(ILogsAppService logsAppService)
        {
            _logsAppService = logsAppService;
        }

        public LogsDetailsDto Log { get; set; }

        public async Task OnGetAsync(Guid id)
        {
            Log = await _logsAppService.GetDetailsAsync(id);
        }
    }
}