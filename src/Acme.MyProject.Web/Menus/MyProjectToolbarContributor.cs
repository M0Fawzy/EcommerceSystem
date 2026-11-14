using Acme.MyProject.Web.Components.CartCount;
using System.Threading.Tasks;
using Volo.Abp.AspNetCore.Mvc.UI.Theme.Shared.Toolbars;

namespace Acme.MyProject.Web
{
    public class MyProjectToolbarContributor : IToolbarContributor
    {
        public Task ConfigureToolbarAsync(IToolbarConfigurationContext context)
        {
            if (context.Toolbar.Name == StandardToolbars.Main)
            {
                context.Toolbar.Items.Insert(0, new ToolbarItem(typeof(CartCountViewComponent)));
            }

            return Task.CompletedTask;
        }
    }
}