using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using Volo.Abp.Users;

namespace Acme.MyProject.Web.Pages;


public class IndexModel : MyProjectPageModel
{
    private readonly ICurrentUser _currentUser;
    public IndexModel(ICurrentUser currentUser) {
        _currentUser = currentUser;
    }
    public IActionResult OnGet()
    {
        if (_currentUser.IsInRole("admin"))
        {
            return RedirectToPage("/Product");
        }
        return RedirectToPage("/Shop");
    }
}
