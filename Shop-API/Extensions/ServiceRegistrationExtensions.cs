using Shop_API.Logics.Helpers.OrderHelpers;
using Shop_API.Logics.IServices.IAnalyticsServices;
using Shop_API.Logics.IServices.IAttributeServices;
using Shop_API.Logics.IServices.IAuthServices;
using Shop_API.Logics.IServices.IBlogServices;
using Shop_API.Logics.IServices.IBrandServices;
using Shop_API.Logics.IServices.ICartServices;
using Shop_API.Logics.IServices.ICategoryServices;
using Shop_API.Logics.IServices.IDashboardServices;
using Shop_API.Logics.IServices.IDiscountServices;
using Shop_API.Logics.IServices.IDownloadServices;
using Shop_API.Logics.IServices.IFileServices;
using Shop_API.Logics.IServices.IMediaServices;
using Shop_API.Logics.IServices.IOrderServices;
using Shop_API.Logics.IServices.IPaymentServices;
using Shop_API.Logics.IServices.IProductServices;
using Shop_API.Logics.IServices.IReportServices;
using Shop_API.Logics.IServices.IReturnServices;
using Shop_API.Logics.IServices.IRoleServices;
using Shop_API.Logics.IServices.ISecurityServices;
using Shop_API.Logics.IServices.ISeoServices;
using Shop_API.Logics.IServices.ISettingServices;
using Shop_API.Logics.IServices.IShippingServices;
using Shop_API.Logics.IServices.ISiteServices;
using Shop_API.Logics.IServices.IStoreServices;
using Shop_API.Logics.IServices.IUserServices;
using Shop_API.Logics.IServices.IVariantServices;
using Shop_API.Logics.Services.AnalyticsServices;
using Shop_API.Logics.Services.AttributeServices;
using Shop_API.Logics.Services.AuthServices;
using Shop_API.Logics.Services.BlogServices;
using Shop_API.Logics.Services.BrandServices;
using Shop_API.Logics.Services.CartServices;
using Shop_API.Logics.Services.CategoryServices;
using Shop_API.Logics.Services.DashboardServices;
using Shop_API.Logics.Services.DiscountServices;
using Shop_API.Logics.Services.DownloadServices;
using Shop_API.Logics.Services.FileServices;
using Shop_API.Logics.Services.MediaServices;
using Shop_API.Logics.Services.OrderServices;
using Shop_API.Logics.Services.PaymentServices;
using Shop_API.Logics.Services.ProductServices;
using Shop_API.Logics.Services.ReportServices;
using Shop_API.Logics.Services.ReturnServices;
using Shop_API.Logics.Services.RoleServices;
using Shop_API.Logics.Services.SecurityServices;
using Shop_API.Logics.Services.SeoServices;
using Shop_API.Logics.Services.SettingServices;
using Shop_API.Logics.Services.ShippingServices;
using Shop_API.Logics.Services.SiteServices;
using Shop_API.Logics.Services.StoreServices;
using Shop_API.Logics.Services.UserServices;
using Shop_API.Logics.Services.VariantServices;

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
        services.AddHttpClient<IPaymentGateway, ZarinpalGateway>(client => client.Timeout = TimeSpan.FromSeconds(15));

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