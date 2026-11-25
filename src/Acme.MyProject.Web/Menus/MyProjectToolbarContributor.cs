using Acme.MyProject.Web.Components.CartCount;
using Acme.MyProject.Web.Components.LoginLink;
using Microsoft.Extensions.DependencyInjection;
using System.Threading.Tasks;
using Volo.Abp.AspNetCore.Mvc.UI.Theme.Shared.Toolbars;
using Volo.Abp.Users;

namespace Acme.MyProject.Web
{
    public class MyProjectToolbarContributor : IToolbarContributor
    {
        public Task ConfigureToolbarAsync(IToolbarConfigurationContext context)
        {
            if (context.Toolbar.Name == StandardToolbars.Main)
            {
                context.Toolbar.Items.Insert(0, new ToolbarItem(typeof(CartCountViewComponent)));
                var currentUser = context.ServiceProvider.GetRequiredService<ICurrentUser>();
                if (!currentUser.IsAuthenticated)
                {
                    context.Toolbar.Items.Add(new ToolbarItem(typeof(LoginLinkViewComponent)));
                }
            }

            return Task.CompletedTask;
        }
    }
}