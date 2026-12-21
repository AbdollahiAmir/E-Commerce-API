using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Shop_API.Models.AnalyticsModels;
using Shop_API.Models.AttributeModels;
using Shop_API.Models.AuthModels;
using Shop_API.Models.BlogModels;
using Shop_API.Models.BrandModels;
using Shop_API.Models.CartModels;
using Shop_API.Models.CategoryModels;
using Shop_API.Models.DashboardModels;
using Shop_API.Models.DiscountModels;
using Shop_API.Models.DownloadModels;
using Shop_API.Models.FileModels;
using Shop_API.Models.OrderModels;
using Shop_API.Models.PageModels;
using Shop_API.Models.PaymentModels;
using Shop_API.Models.ProductModels;
using Shop_API.Models.ReturnModels;
using Shop_API.Models.SecurityModels;
using Shop_API.Models.SettingModels;
using Shop_API.Models.ShippingModels;
using Shop_API.Models.SiteModels;
using Shop_API.Models.VariantModels;

namespace Shop_API.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, int>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductVariant> ProductVariants => Set<ProductVariant>();
    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Shop_API.Models.MediaModels.Media> Media => Set<Shop_API.Models.MediaModels.Media>();
    public DbSet<ProductAttribute> ProductAttributes => Set<ProductAttribute>();
    public DbSet<VariantAttribute> VariantAttributes => Set<VariantAttribute>();
    public DbSet<ProductVariantImage> ProductVariantImages => Set<ProductVariantImage>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<FileAsset> FileAssets => Set<FileAsset>();
    public DbSet<ProductFile> ProductFiles => Set<ProductFile>();
    public DbSet<DownloadRecord> DownloadRecords => Set<DownloadRecord>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Page> Pages => Set<Page>();
    public DbSet<PageImage> PageImages => Set<PageImage>();
    public DbSet<StaticPageSlot> StaticPageSlots => Set<StaticPageSlot>();
    public DbSet<ContactMessage> ContactMessages => Set<ContactMessage>();
    public DbSet<DashboardShortcut> DashboardShortcuts => Set<DashboardShortcut>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<LoginAttempt> LoginAttempts => Set<LoginAttempt>();
    public DbSet<Province> Provinces => Set<Province>();
    public DbSet<City> Cities => Set<City>();
    public DbSet<Address> Addresses => Set<Address>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<OrderStatusHistory> OrderStatusHistories => Set<OrderStatusHistory>();
    public DbSet<ReturnRequest> ReturnRequests => Set<ReturnRequest>();
    public DbSet<ReturnItem> ReturnItems => Set<ReturnItem>();
    public DbSet<AppSetting> AppSettings => Set<AppSetting>();
    public DbSet<SiteAppearance> SiteAppearances => Set<SiteAppearance>();
    public DbSet<StoreProfile> StoreProfiles => Set<StoreProfile>();
    public DbSet<BlogPost> BlogPosts => Set<BlogPost>();
    public DbSet<BlogPostImage> BlogPostImages => Set<BlogPostImage>();
    public DbSet<BlogPostSlug> BlogPostSlugs => Set<BlogPostSlug>();
    public DbSet<BlogCategory> BlogCategories => Set<BlogCategory>();
    public DbSet<BlogTag> BlogTags => Set<BlogTag>();
    public DbSet<BlogPostTag> BlogPostTags => Set<BlogPostTag>();
    public DbSet<BlogPostProduct> BlogPostProducts => Set<BlogPostProduct>();
    public DbSet<BlogComment> BlogComments => Set<BlogComment>();
    public DbSet<PageViewStat> PageViewStats => Set<PageViewStat>();
    public DbSet<Discount> Discounts => Set<Discount>();
    public DbSet<DiscountProduct> DiscountProducts => Set<DiscountProduct>();
    public DbSet<DiscountUser> DiscountUsers => Set<DiscountUser>();
    public DbSet<DiscountCategory> DiscountCategories => Set<DiscountCategory>();
    public DbSet<DiscountBrand> DiscountBrands => Set<DiscountBrand>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<IdentityUserRole<int>>().ToTable("UserRoles");
        modelBuilder.Entity<IdentityUserClaim<int>>().ToTable("UserClaims");
        modelBuilder.Entity<IdentityUserLogin<int>>().ToTable("UserLogins");
        modelBuilder.Entity<IdentityUserToken<int>>().ToTable("UserTokens");
        modelBuilder.Entity<IdentityRoleClaim<int>>().ToTable("RoleClaims");

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}