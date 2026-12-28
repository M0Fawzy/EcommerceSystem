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
            ApplicationMenuItem Group(string name, string text, string icon, params ApplicationMenuItem[] items)
            {
                var group = new ApplicationMenuItem(name, text, icon: icon);
                foreach (var item in items)
                {
                    group.AddItem(item);
                }
                return group;
            }

            context.Menu.Items.Add(Group("Catalog", l["Menu:Catalog"], "fas fa-box",
                new ApplicationMenuItem("Product", l["Menu:Products"], "/Product", icon: "fas fa-box"),
                new ApplicationMenuItem("Category", l["Menu:Categories"], "/Category", icon: "fas fa-tags"),
                new ApplicationMenuItem("Offer", l["Menu:Offers"], "/Offer", icon: "fas fa-percent")));

            context.Menu.Items.Add(new ApplicationMenuItem(
                "Orderadmin", l["Menu:Orders"], "/Orderadmin", icon: "fas fa-clipboard-list"));

            context.Menu.Items.Add(Group("Stock", l["Menu:Stock"], "fas fa-warehouse",
                new ApplicationMenuItem("Inventory", l["Menu:Inventory"], "/Inventory", icon: "fas fa-warehouse"),
                new ApplicationMenuItem("Warehouse", l["Menu:Warehouses"], "/Warehouse", icon: "fas fa-building"),
                new ApplicationMenuItem("StockMovement", l["Menu:StockMovements"], "/StockMovement", icon: "fas fa-boxes")));

            context.Menu.Items.Add(Group("Logistics", l["Menu:Logistics"], "fas fa-truck",
                new ApplicationMenuItem("Carrier", l["Menu:Carriers"], "/Carrier", icon: "fas fa-building"),
                new ApplicationMenuItem("Delegates", l["Menu:Delegates"], "/Delegates", icon: "fas fa-truck"),
                new ApplicationMenuItem("TripFees", l["Menu:TripFees"], "/TripFees", icon: "fas fa-route")));

            context.Menu.Items.Add(Group("Finance", l["Menu:Finance"], "fas fa-coins",
                new ApplicationMenuItem("Suppliers", l["Menu:Suppliers"], "/Suppliers", icon: "fas fa-industry"),
                new ApplicationMenuItem("Purchases", l["Menu:Purchases"], "/Purchases", icon: "fas fa-file-invoice-dollar"),
                new ApplicationMenuItem("CashBook", l["Menu:CashBook"], "/CashBook", icon: "fas fa-book"),
                new ApplicationMenuItem("Statements", l["Menu:Statements"], "/Statements", icon: "fas fa-file-invoice"),
                new ApplicationMenuItem("VatReturn", l["Menu:VatReturn"], "/VatReturn", icon: "fas fa-percent"),
                new ApplicationMenuItem("Reports", l["Menu:Reports"], "/Reports", icon: "fas fa-chart-line")));

            context.Menu.Items.Add(Group("Accounting", l["Menu:Accounting"], "fas fa-balance-scale",
                new ApplicationMenuItem("Journal", l["Menu:Journal"], "/Journal", icon: "fas fa-book-open"),
                new ApplicationMenuItem("GeneralLedger", l["Menu:GeneralLedger"], "/GeneralLedger", icon: "fas fa-book"),
                new ApplicationMenuItem("TrialBalance", l["Menu:TrialBalance"], "/TrialBalance", icon: "fas fa-balance-scale-left"),
                new ApplicationMenuItem("ProfitLoss", l["Menu:ProfitLoss"], "/ProfitLoss", icon: "fas fa-file-invoice-dollar"),
                new ApplicationMenuItem("Budget", l["Menu:Budget"], "/Budget", icon: "fas fa-pencil-ruler"),
                new ApplicationMenuItem("BudgetVsActual", l["Menu:BudgetVsActual"], "/BudgetVsActual", icon: "fas fa-chart-bar"),
                new ApplicationMenuItem("LedgerSetup", l["Menu:LedgerSetup"], "/LedgerSetup", icon: "fas fa-cog")));

            context.Menu.Items.Add(Group("Audit", l["Menu:Audit"], "fas fa-history",
                new ApplicationMenuItem("Logs", l["Menu:Logs"], "/Logs", icon: "fas fa-history"),
                new ApplicationMenuItem("EntityChanges", l["Menu:EntityChanges"], "/EntityChanges", icon: "fas fa-exchange-alt")));
        }
        else if (currentUser.IsInRole("delegate"))
        {
            context.Menu.Items.Add(new ApplicationMenuItem(
                "Deliveries", l["Menu:Deliveries"], "/Deliveries", icon: "fas fa-truck"));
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
        if (currentUser.IsAuthenticated && !currentUser.IsInRole("admin") && !currentUser.IsInRole(AppRoles.Delegate))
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
