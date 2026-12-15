using Acme.MyProject.Localization;
using Acme.MyProject.MultiTenancy;
using Microsoft.Extensions.DependencyInjection;
using System.Threading.Tasks;
using Volo.Abp.Identity.Web.Navigation;
using Volo.Abp.SettingManagement.Web.Navigation;
using Volo.Abp.TenantManagement.Web.Navigation;
using System.Linq;
using Volo.Abp.Application.Dtos;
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

    private async Task ConfigureMainMenuAsync(MenuConfigurationContext context)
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
        "Delegates", l["Menu:Delegates"], "/Delegates", icon: "fas fa-truck"));

            context.Menu.Items.Add(new ApplicationMenuItem(
    "Suppliers", l["Menu:Suppliers"], "/Suppliers", icon: "fas fa-industry"));

            context.Menu.Items.Add(new ApplicationMenuItem(
    "Warehouse", l["Menu:Warehouses"], "/Warehouse", icon: "fas fa-building"));


            context.Menu.Items.Add(new ApplicationMenuItem(
    "StockMovement", l["Menu:StockMovements"], "/StockMovement", icon: "fas fa-boxes"));

            context.Menu.Items.Add(new ApplicationMenuItem(
    "Purchases", l["Menu:Purchases"], "/Purchases", icon: "fas fa-file-invoice-dollar"));

            context.Menu.Items.Add(new ApplicationMenuItem(
    "CashBook", l["Menu:CashBook"], "/CashBook", icon: "fas fa-book"));

            context.Menu.Items.Add(new ApplicationMenuItem(
    "Statements", l["Menu:Statements"], "/Statements", icon: "fas fa-file-invoice"));

            context.Menu.Items.Add(new ApplicationMenuItem(
    "TripFees", l["Menu:TripFees"], "/TripFees", icon: "fas fa-route"));

            context.Menu.Items.Add(new ApplicationMenuItem(
    "Reports", l["Menu:Reports"], "/Reports", icon: "fas fa-chart-line"));

        }
        else if (currentUser.IsInRole("delegate"))
        {
            context.Menu.Items.Add(new ApplicationMenuItem(
                "Deliveries", l["Menu:Deliveries"], "/Deliveries", icon: "fas fa-truck"));
        }
        else if (currentUser.IsInRole(AppRoles.Supplier))
        {
            context.Menu.Items.Add(new ApplicationMenuItem(
                "MyPurchases", l["Menu:MyPurchases"], "/MyPurchases", icon: "fas fa-file-invoice"));
            context.Menu.Items.Add(new ApplicationMenuItem(
                "MyPrices", l["Menu:MyPrices"], "/MyPrices", icon: "fas fa-tags"));
        }
        else
        {
            var shop = new ApplicationMenuItem("Shop", l["Menu:Shop"], icon: "fas fa-store");
            shop.AddItem(new ApplicationMenuItem("Shop.All", l["Shop:AllProducts"], "/Shop", icon: "fas fa-th-large"));

            var categoryService = context.ServiceProvider.GetRequiredService<ICategoryAppService>();
            var categories = (await categoryService.GetListAsync(
                new PagedAndSortedResultRequestDto { MaxResultCount = 1000 })).Items;

            foreach (var parent in categories.Where(c => c.ParentId == null).OrderBy(c => c.Name))
            {
                var children = categories.Where(c => c.ParentId == parent.Id).OrderBy(c => c.Name).ToList();
                if (children.Count == 0)
                {
                    shop.AddItem(new ApplicationMenuItem(
                        $"Shop.Cat.{parent.Id}", parent.Name, $"/Shop?filterString={parent.Id}"));
                }
                else
                {
                    var group = new ApplicationMenuItem($"Shop.Group.{parent.Id}", parent.Name);
                    group.AddItem(new ApplicationMenuItem(
                        $"Shop.Cat.{parent.Id}", l["Shop:AllOf", parent.Name], $"/Shop?filterString={parent.Id}"));
                    foreach (var child in children)
                    {
                        group.AddItem(new ApplicationMenuItem(
                            $"Shop.Cat.{child.Id}", child.Name, $"/Shop?filterString={child.Id}"));
                    }
                    shop.AddItem(group);
                }
            }
            context.Menu.Items.Add(shop);
        }
        if (currentUser.IsAuthenticated && !currentUser.IsInRole("admin") && !currentUser.IsInRole(AppRoles.Delegate) && !currentUser.IsInRole(AppRoles.Supplier))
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

    }
}
