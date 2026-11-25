using Acme.MyProject.Localization;
using Acme.MyProject.MultiTenancy;
using Microsoft.Extensions.DependencyInjection;
using System.Threading.Tasks;
using Volo.Abp.Identity.Web.Navigation;
using Volo.Abp.SettingManagement.Web.Navigation;
using Volo.Abp.TenantManagement.Web.Navigation;
using Volo.Abp.UI.Navigation;

namespace Acme.MyProject.Web.Menus;

public class MyProjectMenuContributor : IMenuContributor
{
    public async Task ConfigureMenuAsync(MenuConfigurationContext context)
    {
        if (context.Menu.Name == StandardMenus.Main)
        {
            await ConfigureMainMenuAsync(context);
        }
    }

    private Task ConfigureMainMenuAsync(MenuConfigurationContext context)
    {
        var administration = context.Menu.GetAdministration();
        var l = context.GetLocalizer<MyProjectResource>();
        var currentUser = context.ServiceProvider.GetRequiredService<Volo.Abp.Users.ICurrentUser>();

        if (currentUser.IsInRole("admin"))
        {
            context.Menu.Items.Add(new ApplicationMenuItem(
                "Product", l["Menu:Products"], "/Product", icon: "fas fa-box"));
            context.Menu.Items.Add(new ApplicationMenuItem(
                "Category", l["Menu:Categories"], "/Category", icon: "fas fa-tags"));
            context.Menu.Items.Add(new ApplicationMenuItem(
                "Orderadmin", l["Menu:Orders"], "/Orderadmin", icon: "fas fa-clipboard-list"));
            //context.Menu.Items.Add(new ApplicationMenuItem(
            //    "Question", l["Menu:Questions"], "/Question", icon: "fas fa-question-circle"));
            context.Menu.Items.Add(new ApplicationMenuItem(
                "Logs", l["Menu:Logs"], "/Logs", icon: "fas fa-history"));
            context.Menu.Items.Add(new ApplicationMenuItem(
                "EntityChanges", l["Menu:EntityChanges"], "/EntityChanges", icon: "fas fa-exchange-alt"));
            context.Menu.Items.Add(new ApplicationMenuItem(
                "Inventory", l["Menu:Inventory"], "/Inventory", icon: "fas fa-warehouse"));
            context.Menu.Items.Add(new ApplicationMenuItem(
                "Offer", l["Menu:Offers"], "/Offer", icon: "fas fa-percent"));
            context.Menu.Items.Add(new ApplicationMenuItem(
  "Carrier", l["Menu:Carriers"], "/Carrier", icon: "fas fa-building"));
            context.Menu.Items.Add(new ApplicationMenuItem(
    "Warehouse", l["Menu:Warehouses"], "/Warehouse", icon: "fas fa-building"));

            context.Menu.Items.Add(new ApplicationMenuItem(
    "StockMovement", l["Menu:StockMovements"], "/StockMovement", icon: "fas fa-boxes"));
        }
        else
        {
            context.Menu.Items.Add(new ApplicationMenuItem(
                "Shop", l["Menu:Shop"], "/Shop", icon: "fas fa-store"));
        }
         if((currentUser.IsAuthenticated && !currentUser.IsInRole("admin")))
        {
            context.Menu.Items.Add(new ApplicationMenuItem(
                "Orderclient", l["Menu:MyOrders"], "/Orderclient", icon: "fas fa-receipt"));
            context.Menu.Items.Add(new ApplicationMenuItem(
                "Wallet", l["Menu:Wallet"], "/Wallet", icon: "fas fa-wallet"));
            
        }
        

        if (MultiTenancyConsts.IsEnabled)
        {
            administration.SetSubItemOrder(TenantManagementMenuNames.GroupName, 1);
        }
        else
        {
            administration.TryRemoveMenuItem(TenantManagementMenuNames.GroupName);
        }

        administration.SetSubItemOrder(IdentityMenuNames.GroupName, 2);
        administration.SetSubItemOrder(SettingManagementMenuNames.GroupName, 3);

        return Task.CompletedTask;
    }
}
