using Shop_API.Constants;
using Shop_API.Logics.IServices.IFileServices;
using Shop_API.Logics.IServices.ISettingServices;

namespace Shop_API.Logics.Services.FileServices
{
    public class FileRecoveryService : BackgroundService
    {
        private static readonly TimeSpan InitialDelay = TimeSpan.FromSeconds(20);

        private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

        private static readonly TimeSpan OrphanMinAge = TimeSpan.FromHours(2);

        private const int CleanupEveryTicks = 30;

        private int _tick;

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<FileRecoveryService> _logger;

        public FileRecoveryService(IServiceScopeFactory scopeFactory, ILogger<FileRecoveryService> logger)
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
                    await RecoverAsync(stoppingToken);
                }
                while (await timer.WaitForNextTickAsync(stoppingToken));
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
            }
        }

        private async Task RunAsync(Func<Task> action, string failureMessage, CancellationToken cancellationToken)
        {
            try
            {
                await action();
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "{Message}", failureMessage);
            }
        }

        private async Task RecoverAsync(CancellationToken cancellationToken)
        {
            await using var scope = _scopeFactory.CreateAsyncScope();

            var files = scope.ServiceProvider.GetRequiredService<IFileService>();

            await RunAsync(async () =>
            {
                var count = await files.RecoverPendingUploadsAsync(cancellationToken);

                if (count > 0)
                {
                    _logger.LogInformation("{Count} آپلود ناقص فایل بازیابی و پاک‌سازی شد.", count);
                }
            }, "بازیابی آپلودهای ناقص فایل ناموفق بود.", cancellationToken);

            await RunAsync(async () =>
            {
                var count = await files.RecoverPendingDeletionsAsync(cancellationToken);

                if (count > 0)
                {
                    _logger.LogInformation("{Count} فایل نیمه‌حذف‌شده پاک‌سازی شد.", count);
                }
            }, "بازیابی حذف‌های ناقص فایل ناموفق بود.", cancellationToken);

            if (_tick++ % CleanupEveryTicks != 0)
            {
                return;
            }

            await RunAsync(async () =>
            {
                var settings = scope.ServiceProvider.GetRequiredService<ISettingService>();

                var hours = await settings.GetValueAsync(SettingKeys.UnusedFileRetentionHours, cancellationToken);

                if (hours > 0)
                {
                    var count = await files.CleanupUnusedAsync(TimeSpan.FromHours(hours), cancellationToken);

                    if (count > 0)
                    {
                        _logger.LogInformation("{Count} فایل بی‌استفاده پاک‌سازی شد.", count);
                    }
                }
            }, "پاک‌سازی فایل‌های بی‌استفاده ناموفق بود.", cancellationToken);

            await RunAsync(async () =>
            {
                var count = await files.CleanupOrphansAsync(OrphanMinAge, cancellationToken);

                if (count > 0)
                {
                    _logger.LogInformation("{Count} فایل روی دیسک که رکوردی نداشت پاک‌سازی شد.", count);
                }
            }, "پاک‌سازی فایل‌های بدون رکورد ناموفق بود.", cancellationToken);
        }
    }
}
