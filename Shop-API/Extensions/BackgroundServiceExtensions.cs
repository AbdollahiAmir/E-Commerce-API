using Shop_API.Logics.Helpers.OrderHelpers;
using Shop_API.Logics.Services.AuthServices;
using Shop_API.Logics.Services.FileServices;
using Shop_API.Logics.Services.MediaServices;
using Shop_API.Logics.Services.OrderServices;
using Shop_API.Logics.Services.SecurityServices;

namespace Shop_API.Extensions;

public static class BackgroundServiceExtensions
{
    public static IServiceCollection AddBackgroundJobs(this IServiceCollection services)
    {
        services.AddHostedService<MediaDeletionRecoveryService>();
        services.AddHostedService<OrderExpiryService>();
        services.AddHostedService<FileRecoveryService>();
        services.AddHostedService<RefreshTokenCleanupService>();
        services.AddHostedService<SecurityLogCleanupService>();

        return services;
    }
}