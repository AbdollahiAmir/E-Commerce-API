using Shop_API.Logics.IServices.IProductServices;

namespace Shop_API.Logics.Services.ProductServices
{
    public class DownloadStorageCleanupService : BackgroundService
    {
        private static readonly TimeSpan InitialDelay = TimeSpan.FromMinutes(2);

        private static readonly TimeSpan Interval = TimeSpan.FromHours(6);

        private static readonly TimeSpan MinAge = TimeSpan.FromHours(2);

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<DownloadStorageCleanupService> _logger;

        public DownloadStorageCleanupService(IServiceScopeFactory scopeFactory, ILogger<DownloadStorageCleanupService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                await Task.Delay(InitialDelay, stoppingToken);

                using var timer = new PeriodicTimer(Interval);

                do
                {
                    await CleanAsync(stoppingToken);
                }
                while (await timer.WaitForNextTickAsync(stoppingToken));
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
            }
        }

        private async Task CleanAsync(CancellationToken cancellationToken)
        {
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();

                var service = scope.ServiceProvider.GetRequiredService<IProductFileService>();

                var removed = await service.CleanupOrphansAsync(MinAge, cancellationToken);

                if (removed > 0)
                {
                    _logger.LogInformation("{Count} فایل دانلودی بدون مرجع پاک‌سازی شد.", removed);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "پاک‌سازی فایل‌های دانلودی ناموفق بود.");
            }
        }
    }
}
