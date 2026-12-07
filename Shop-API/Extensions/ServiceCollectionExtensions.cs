namespace Shop_API.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApplicationServices(
        this IServiceCollection services,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        services.AddApiServices();

        services.AddDatabase(configuration);

        services.AddApplicationOptions(configuration, environment);

        services.AddIdentitySetup();

        services.AddJwtAuthentication();

        services.AddPermissionAuthorization();

        services.AddApplicationRateLimiting();

        services.AddAuthAppServices();

        services.AddMediaAppServices();

        services.AddProductAppServices();

        services.AddShopAppServices();

        services.AddBlogAppServices();

        services.AddSeoAppServices();

        services.AddBackgroundJobs();

        return services;
    }
}