using Acme.MyProject.Entities;
using Microsoft.EntityFrameworkCore;
using System.Reflection.Emit;
using Volo.Abp.AuditLogging.EntityFrameworkCore;
using Volo.Abp.BackgroundJobs.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.FeatureManagement.EntityFrameworkCore;
using Volo.Abp.Identity;
using Volo.Abp.Identity.EntityFrameworkCore;
using Volo.Abp.OpenIddict.EntityFrameworkCore;
using Volo.Abp.PermissionManagement.EntityFrameworkCore;
using Volo.Abp.SettingManagement.EntityFrameworkCore;
using Volo.Abp.TenantManagement;

using Volo.Abp.TenantManagement.EntityFrameworkCore;

namespace Acme.MyProject.EntityFrameworkCore;

[ReplaceDbContext(typeof(IIdentityDbContext))]
[ReplaceDbContext(typeof(ITenantManagementDbContext))]
[ConnectionStringName("Default")]
public class MyProjectDbContext :
    AbpDbContext<MyProjectDbContext>,
    IIdentityDbContext,
    ITenantManagementDbContext
{
    /* Add DbSet properties for your Aggregate Roots / Entities here. */

    #region Entities from the modules
    public DbSet<Product> Products { get; set; }
    public DbSet<Category> Categories { get; set; }
    public DbSet<Order> Orders { get; set; }
    public DbSet<Cart> Carts { get; set; }
    public DbSet<OrderProduct> OrderProducts { get; set; }
    public DbSet<CategoryProduct> CategoryProducts { get; set; }
    public DbSet<OfferProduct> OfferProducts { get; set; }
    public DbSet<ReturnRequest> ReturnRequests { get; set; }
    public DbSet<StockMovement> StockMovements { get; set; }
    public DbSet<Warehouse> Warehouses { get; set; }
    public DbSet<WarehouseStock> WarehouseStocks { get; set; }
    public DbSet<Question> Questions { get; set; }
    public DbSet<QuestionOption> QuestionOptions { get; set; }
    public DbSet<Answer> Answers { get; set; }
    public DbSet<Inventory> Inventories { get; set; }
    public DbSet<Offer> Offers { get; set; }
    public DbSet<ProductImage> ProductImages { get; set; }
    public DbSet<ProductFeedback> ProductFeedbacks { get; set; }
    public DbSet<Carrier> Carriers { get; set; }
    public DbSet<Wallet> Wallets { get; set; }
    public DbSet<WalletTransaction> WalletTransactions { get; set; }
    public DbSet<DeliveryAgent> DeliveryAgents { get; set; }
    public DbSet<AgentHandover> AgentHandovers { get; set; }
    public DbSet<Supplier> Suppliers { get; set; }
    public DbSet<Purchase> Purchases { get; set; }
    public DbSet<PurchaseLine> PurchaseLines { get; set; }
    public DbSet<SupplierPayment> SupplierPayments { get; set; }
    public DbSet<CostLayer> CostLayers { get; set; }
    public DbSet<CostConsumption> CostConsumptions { get; set; }
    public DbSet<FinanceEntry> FinanceEntries { get; set; }
    public DbSet<TripFeeSettlement> TripFeeSettlements { get; set; }
    public DbSet<VatSettlement> VatSettlements { get; set; }
    public DbSet<Account> Accounts { get; set; }
    public DbSet<JournalEntry> JournalEntries { get; set; }
    public DbSet<JournalLine> JournalLines { get; set; }
    public DbSet<BudgetLine> BudgetLines { get; set; }

    /* Notice: We only implemented IIdentityDbContext and ITenantManagementDbContext
     * and replaced them for this DbContext. This allows you to perform JOIN
     * queries for the entities of these modules over the repositories easily. You
     * typically don't need that for other modules. But, if you need, you can
     * implement the DbContext interface of the needed module and use ReplaceDbContext
     * attribute just like IIdentityDbContext and ITenantManagementDbContext.
     *
     * More info: Replacing a DbContext of a module ensures that the related module
     * uses this DbContext on runtime. Otherwise, it will use its own DbContext class.
     */

    //Identity
    public DbSet<IdentityUser> Users { get; set; }
    public DbSet<IdentityRole> Roles { get; set; }
    public DbSet<IdentityClaimType> ClaimTypes { get; set; }
    public DbSet<OrganizationUnit> OrganizationUnits { get; set; }
    public DbSet<IdentitySecurityLog> SecurityLogs { get; set; }
    public DbSet<IdentityLinkUser> LinkUsers { get; set; }
    public DbSet<IdentityUserDelegation> UserDelegations { get; set; }
    public DbSet<IdentitySession> Sessions { get; set; }
    // Tenant Management
    public DbSet<Tenant> Tenants { get; set; }
    public DbSet<TenantConnectionString> TenantConnectionStrings { get; set; }

    #endregion

    public MyProjectDbContext(DbContextOptions<MyProjectDbContext> options)
        : base(options)
    {

    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        /* Include modules to your migration db context */

        builder.ConfigurePermissionManagement();
        builder.ConfigureSettingManagement();
        builder.ConfigureBackgroundJobs();
        builder.ConfigureAuditLogging();
        builder.ConfigureIdentity();
        builder.ConfigureOpenIddict();
        builder.ConfigureFeatureManagement();
        builder.ConfigureTenantManagement();

        /* Configure your own tables/entities inside here */

        //builder.Entity<YourEntity>(b =>
        //{
        //    b.ToTable(MyProjectConsts.DbTablePrefix + "YourEntities", MyProjectConsts.DbSchema);
        //    b.ConfigureByConvention(); //auto configure for the base class props
        //    //...
        //});


        //builder.Entity<Cart>().HasKey(up => new
        //{
        //    up.UserId,
        //    up.ProductId
        //});
        builder.Entity<Cart>().HasOne(p => p.Product).WithMany(up => up.Carts).HasForeignKey(p => p.ProductId);


        //OrderProduct Relationship Hierarchy Structure
        //builder.Entity<OrderProduct>().HasKey(op => new {
        //    op.OrderId,
        //    op.ProductId
        //});
        builder.Entity<OrderProduct>().HasOne(o => o.Order).WithMany(op => op.OrderProducts).HasForeignKey(o => o.OrderId);
        builder.Entity<OrderProduct>().HasOne(p => p.Product).WithMany(op => op.OrderProducts).HasForeignKey(p => p.ProductId);
        builder.Entity<OrderProduct>().HasOne(p => p.Offer).WithMany(op => op.OrderProducts).HasForeignKey(p => p.OfferId).OnDelete(DeleteBehavior.Restrict);



        //CategoryProduct Relationship Hierarchy Structure
        builder.Entity<CategoryProduct>().HasKey(cp => new {
            cp.CategoryId,
            cp.ProductId
        });
        builder.Entity<CategoryProduct>().HasOne(c => c.Category).WithMany(cp => cp.CategoryProducts).HasForeignKey(c => c.CategoryId);
        builder.Entity<CategoryProduct>().HasOne(p => p.Product).WithMany(cp => cp.CategoryProducts).HasForeignKey(p => p.ProductId);

       

        //Category Self Relationship Hierarchy Structure
        builder.Entity<Category>()
            .HasOne(c => c.Parent)
            .WithMany(p => p.ParentCategories)
            .HasForeignKey(c => c.ParentId)
            .OnDelete(DeleteBehavior.Restrict);



        builder.Entity<Question>(entity =>
        {
            entity.HasOne(q => q.Product)
                .WithMany(p => p.Questions)
                .HasForeignKey(q => q.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<Question>(entity =>
        {
            entity.HasMany(q => q.Answers)
                .WithOne(a => a.Question)
                .HasForeignKey(a => a.QuestionId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<Question>(entity =>
        {
            entity.HasMany(q => q.Options)
                .WithOne(o => o.Question)
                .HasForeignKey(o => o.QuestionId)
                .OnDelete(DeleteBehavior.Restrict);
        });
      
        builder.Entity<Answer>(entity =>
        {
            entity.HasOne(a => a.QuestionOption)
                .WithMany(o => o.Answers)
                .HasForeignKey(a => a.QuestionOptionId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<Answer>(entity =>
        {
            entity.HasOne(a => a.User)
                .WithMany()
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<Inventory>(entity =>
        {
            entity.HasOne(i => i.Product)
                .WithOne(q => q.Inventory)
                .HasForeignKey<Inventory>(i => i.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        builder.Entity<OfferProduct>().HasKey(cp => new {
            cp.OfferId,
            cp.ProductId
        });
        builder.Entity<OfferProduct>().HasOne(c => c.Offer).WithMany(cp => cp.OfferProducts).HasForeignKey(c => c.OfferId);
        builder.Entity<OfferProduct>().HasOne(p => p.Product).WithMany(cp => cp.OfferProducts).HasForeignKey(p => p.ProductId);

        builder.Entity<Cart>(entity =>
        {
            entity.HasOne(a => a.Offer)
                .WithMany(o =>o.Carts )
                .HasForeignKey(a => a.OfferId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ProductImage>(entity =>
        {
            entity.HasOne(a => a.Product)
                .WithMany(o => o.Images)
                .HasForeignKey(a => a.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ProductFeedback>(entity =>
        {
            entity.Property(f => f.Text).IsRequired().HasMaxLength(ProductFeedbackConsts.MaxTextLength);
            entity.HasOne(f => f.Product)
                .WithMany(p => p.Feedbacks)
                .HasForeignKey(f => f.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(f => f.User)
                .WithMany()
                .HasForeignKey(f => f.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<StockMovement>(entity =>
        {
            entity.HasOne(a => a.Product)
                .WithMany()
                .HasForeignKey(a => a.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(f => f.User)
                .WithMany()
                .HasForeignKey(f => f.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(m => m.Warehouse).WithMany()
    .HasForeignKey(m => m.WarehouseId).OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<Purchase>().WithMany()
    .HasForeignKey(m => m.PurchaseId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ReturnRequest>(entity =>
        {
            entity.Property(r => r.Note).HasMaxLength(ReturnRequestConsts.MaxNoteLength);
            entity.HasOne(r => r.Order).WithMany().HasForeignKey(r => r.OrderId).OnDelete(DeleteBehavior.Restrict);
        });


        builder.Entity<Warehouse>(entity =>
        {
            entity.Property(w => w.Name).IsRequired().HasMaxLength(WarehouseConsts.MaxNameLength);
        });

        builder.Entity<WarehouseStock>(entity =>
        {
            entity.HasKey(ws => new { ws.WarehouseId, ws.ProductId });
            entity.HasOne(ws => ws.Warehouse).WithMany(w => w.Stocks)
                .HasForeignKey(ws => ws.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(ws => ws.Product).WithMany()
                .HasForeignKey(ws => ws.ProductId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Carrier>(entity =>
        {
            entity.Property(c => c.Name).IsRequired().HasMaxLength(CarrierConsts.MaxNameLength);
            entity.Property(c => c.Phone).HasMaxLength(CarrierConsts.MaxPhoneLength);
            entity.Property(c => c.Address).HasMaxLength(CarrierConsts.MaxAddressLength);
            entity.HasMany(c => c.Orders).WithOne(o => o.Carrier)
                .HasForeignKey(o => o.CarrierId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(c => c.ReturnRequests).WithOne(r => r.Carrier)
                .HasForeignKey(r => r.CarrierId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Wallet>(entity =>
        {
            entity.HasIndex(w => w.UserId).IsUnique();
        });

        builder.Entity<WalletTransaction>(entity =>
        {
            entity.HasOne(t => t.Wallet).WithMany(w => w.Transactions)
                .HasForeignKey(t => t.WalletId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<DeliveryAgent>(entity =>
        {
            entity.Property(a => a.Vehicle).HasMaxLength(DeliveryAgentConsts.MaxVehicleLength);
            entity.Property(a => a.PlateNumber).HasMaxLength(DeliveryAgentConsts.MaxPlateLength);
            entity.HasIndex(a => a.UserId).IsUnique();
            entity.HasOne(a => a.User).WithMany().HasForeignKey(a => a.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<AgentHandover>(entity =>
        {
            entity.Property(h => h.Note).HasMaxLength(DeliveryAgentConsts.MaxNoteLength);
            entity.HasOne(h => h.DeliveryAgent).WithMany(a => a.Handovers)
                .HasForeignKey(h => h.DeliveryAgentId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Order>(entity =>
        {
            entity.Property(o => o.FailureReason).HasMaxLength(DeliveryAgentConsts.MaxReasonLength);
            entity.HasOne(o => o.DeliveryAgent).WithMany(a => a.Orders)
                .HasForeignKey(o => o.DeliveryAgentId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<TripFeeSettlement>().WithMany()
    .HasForeignKey(o => o.TripFeeSettlementId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Supplier>(entity =>
        {
            entity.Property(s => s.Name).IsRequired().HasMaxLength(SupplierConsts.MaxNameLength);
            entity.Property(s => s.Phone).HasMaxLength(SupplierConsts.MaxPhoneLength);
            entity.Property(s => s.Address).HasMaxLength(SupplierConsts.MaxAddressLength);
        });



        builder.Entity<Purchase>(entity =>
        {
            entity.HasOne(p => p.Supplier).WithMany(s => s.Purchases)
                .HasForeignKey(p => p.SupplierId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(p => p.Warehouse).WithMany()
                .HasForeignKey(p => p.WarehouseId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<PurchaseLine>(entity =>
        {
            entity.HasOne(l => l.Purchase).WithMany(p => p.Lines)
                .HasForeignKey(l => l.PurchaseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(l => l.Product).WithMany()
                .HasForeignKey(l => l.ProductId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<SupplierPayment>(entity =>
        {
            entity.Property(p => p.Note).HasMaxLength(FinanceConsts.MaxNoteLength);
            entity.HasOne(p => p.Supplier).WithMany(s => s.Payments)
                .HasForeignKey(p => p.SupplierId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(p => p.Purchase).WithMany(pu => pu.Payments)
                .HasForeignKey(p => p.PurchaseId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<CostLayer>(entity =>
        {
            entity.HasIndex(l => new { l.ProductId, l.ReceivedAt });
            entity.HasOne(l => l.Product).WithMany().HasForeignKey(l => l.ProductId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(l => l.PurchaseLine).WithMany().HasForeignKey(l => l.PurchaseLineId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<CostConsumption>(entity =>
        {
            entity.HasIndex(c => c.OrderId);
            entity.HasOne(c => c.CostLayer).WithMany().HasForeignKey(c => c.CostLayerId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<FinanceEntry>(entity =>
        {
            entity.Property(f => f.Description).HasMaxLength(FinanceConsts.MaxNoteLength);
            entity.HasIndex(f => f.Date);
            // the same payment, handover or order can never be booked twice
            entity.HasIndex(f => new { f.Category, f.SourceId }).IsUnique().HasFilter("[SourceId] IS NOT NULL");
        });

        builder.Entity<TripFeeSettlement>(entity =>
        {
            entity.HasIndex(s => new { s.Year, s.Month });
            entity.HasOne(s => s.DeliveryAgent).WithMany().HasForeignKey(s => s.DeliveryAgentId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(s => s.Carrier).WithMany().HasForeignKey(s => s.CarrierId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<VatSettlement>(entity => { entity.HasIndex(v => new { v.Year, v.Month }).IsUnique(); });

        builder.Entity<Account>(entity =>
        {
            entity.Property(a => a.Code).IsRequired().HasMaxLength(10);
            entity.Property(a => a.Name).IsRequired().HasMaxLength(100);
            entity.HasIndex(a => a.Code).IsUnique();
        });

        builder.Entity<JournalEntry>(entity =>
        {
            entity.Property(e => e.Description).IsRequired().HasMaxLength(FinanceConsts.MaxNoteLength);
            entity.HasIndex(e => e.Date);
            // one entry per event: a double click or a retry can never book the same event twice
            entity.HasIndex(e => new { e.Source, e.SourceId, e.Kind }).IsUnique().HasFilter("[SourceId] IS NOT NULL");
        });

        builder.Entity<JournalLine>(entity =>
        {
            entity.Property(l => l.PartyKey).HasMaxLength(50);
            entity.HasIndex(l => l.AccountId);
            entity.HasOne(l => l.JournalEntry).WithMany(e => e.Lines)
                .HasForeignKey(l => l.JournalEntryId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(l => l.Account).WithMany()
                .HasForeignKey(l => l.AccountId).OnDelete(DeleteBehavior.Restrict);
        });


        builder.Entity<BudgetLine>(entity =>
        {
            entity.HasIndex(b => new { b.Year, b.Month, b.AccountId }).IsUnique();
            entity.HasOne(b => b.Account).WithMany().HasForeignKey(b => b.AccountId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
