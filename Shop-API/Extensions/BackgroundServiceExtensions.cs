using Shop_API.Logics.Services.AuthServices;
using Shop_API.Logics.Services.MediaServices;
using Shop_API.Logics.Services.ProductServices;
using Shop_API.Logics.Services.ShopServices;

namespace Shop_API.Extensions;

public static class BackgroundServiceExtensions
{
    public static IServiceCollection AddBackgroundJobs(this IServiceCollection services)
    {
        services.AddHostedService<MediaDeletionRecoveryService>();
        services.AddHostedService<OrderExpiryService>();
        services.AddHostedService<DownloadStorageCleanupService>();
        services.AddHostedService<RefreshTokenCleanupService>();

        return services;
    }
}