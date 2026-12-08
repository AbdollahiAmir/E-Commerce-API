using Shop_API.Options;

namespace Shop_API.Extensions;

public static class OptionsExtensions
{
    public static IServiceCollection AddApplicationOptions(
        this IServiceCollection services,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        services.Configure<ImageStorageOptions>(
            configuration.GetSection(ImageStorageOptions.SectionName));

        services.PostConfigure<ImageStorageOptions>(options =>
        {
            if (!string.IsNullOrWhiteSpace(options.RootPath) &&
                !Path.IsPathFullyQualified(options.RootPath))
            {
                options.RootPath = Path.GetFullPath(
                    Path.Combine(environment.ContentRootPath, options.RootPath));
            }
        });

        services.Configure<DownloadStorageOptions>(
            configuration.GetSection(DownloadStorageOptions.SectionName));

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<ZarinpalOptions>()
            .Bind(configuration.GetSection(ZarinpalOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }
}