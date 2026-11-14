using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Acme.MyProject.Web.Pages
{
    [Authorize(Roles = "admin")]

    public class EntityChangesModel : PageModel
    {
        private readonly IEntityChangesAppService _EntityChangesAppService;
        public EntityChangesModel(IEntityChangesAppService EntityChangesAppService)
        {
            _EntityChangesAppService = EntityChangesAppService;
        }
        public List<EntityChangesDto> Logs { get; set; }
        public async Task OnGetAsync()
        {
            Logs = await _EntityChangesAppService.GetListAsync();
        }
    }
}
