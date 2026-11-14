using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using Volo.Abp.Users;

namespace Acme.MyProject.Web.Pages;

[Authorize]
public class IndexModel : MyProjectPageModel
{
    private readonly ICurrentUser _currentUser;
    public IndexModel(ICurrentUser currentUser) {
        _currentUser = currentUser;
    }
    public async Task <IActionResult> OnGetAsync()
    {
        if (_currentUser.IsInRole("admin"))
            return RedirectToPage("/Product");
        else {
            return RedirectToPage("/Shop");
        }
    }
}
