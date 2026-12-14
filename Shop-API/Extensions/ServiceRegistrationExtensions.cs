using Shop_API.Logics.IServices.IAnalyticsServices;
using Shop_API.Logics.IServices.IAuthServices;
using Shop_API.Logics.IServices.IBlogServices;
using Shop_API.Logics.IServices.IFileServices;
using Shop_API.Logics.IServices.IMediaServices;
using Shop_API.Logics.IServices.IProductServices;
using Shop_API.Logics.IServices.ISeoServices;
using Shop_API.Logics.IServices.IShopServices;
using Shop_API.Logics.Services.AnalyticsServices;
using Shop_API.Logics.Services.AuthServices;
using Shop_API.Logics.Services.BlogServices;
using Shop_API.Logics.Services.FileServices;
using Shop_API.Logics.Services.MediaServices;
using Shop_API.Logics.Services.PaymentServices;
using Shop_API.Logics.Services.ProductServices;
using Shop_API.Logics.Services.SeoServices;
using Shop_API.Logics.Services.ShopServices;

namespace Shop_API.Extensions;

public static class ServiceRegistrationExtensions
{
    public static IServiceCollection AddAuthAppServices(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();

        services.AddSingleton<ITokenService, TokenService>();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IRoleService, RoleService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<ICurrentUser, CurrentUser>();

        return services;
    }

    public static IServiceCollection AddMediaAppServices(this IServiceCollection services)
    {
        services.AddSingleton<IImageService, ImageService>();

        services.AddScoped<IMediaService, MediaService>();

        return services;
    }

    public static IServiceCollection AddProductAppServices(this IServiceCollection services)
    {
        services.AddScoped<IBrandService, BrandService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IAttributeService, AttributeService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IVariantService, VariantService>();
        services.AddScoped<IVariantImageService, VariantImageService>();
        services.AddScoped<IProductImageService, ProductImageService>();

        return services;
    }

    public static IServiceCollection AddShopAppServices(this IServiceCollection services)
    {
        services.AddHttpClient<IPaymentGateway, ZarinpalGateway>(client =>
            client.Timeout = TimeSpan.FromSeconds(15));

        services.AddScoped<ILocationService, LocationService>();
        services.AddScoped<IAddressService, AddressService>();
        services.AddScoped<ICartService, CartService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<ISettingService, SettingService>();
        services.AddScoped<ISiteAppearanceService, SiteAppearanceService>();
        services.AddScoped<IStoreProfileService, StoreProfileService>();
        services.AddDataProtection();
        services.AddSingleton<IDownloadStorage, LocalDownloadStorage>();
        services.AddScoped<IFileService, FileService>();
        services.AddScoped<IProductFileService, ProductFileService>();
        services.AddScoped<IDownloadService, DownloadService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<ISecurityService, SecurityService>();
        services.AddScoped<IDashboardShortcutService, DashboardShortcutService>();
        services.AddScoped<Shop_API.Logics.IServices.IPageServices.IPageService, Shop_API.Logics.Services.PageServices.PageService>();
        services.AddScoped<Shop_API.Logics.IServices.IPageServices.IContactMessageService, Shop_API.Logics.Services.PageServices.ContactMessageService>();
        services.AddScoped<Shop_API.Logics.IServices.IPageServices.IStaticPageService, Shop_API.Logics.Services.PageServices.StaticPageService>();
        services.AddScoped<IPageViewService, PageViewService>();
        services.AddScoped<IStoreService, StoreService>();
        services.AddScoped<IReturnService, ReturnService>();
        services.AddScoped<IDiscountService, DiscountService>();

        return services;
    }

    public static IServiceCollection AddBlogAppServices(this IServiceCollection services)
    {
        services.AddScoped<IBlogService, BlogService>();
        services.AddScoped<IBlogTaxonomyService, BlogTaxonomyService>();
        services.AddScoped<IBlogCommentService, BlogCommentService>();

        return services;
    }

    public static IServiceCollection AddSeoAppServices(this IServiceCollection services)
    {
        services.AddScoped<ISeoService, SeoService>();

        return services;
    }
}