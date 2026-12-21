using Shop_API.Constants;
using Shop_API.Logics.IServices.IMediaServices;
using Shop_API.Logics.IServices.ISettingServices;

namespace Shop_API.Logics.Services.MediaServices
{
    public class MediaDeletionRecoveryService : BackgroundService
    {
        private static readonly TimeSpan InitialDelay =
            TimeSpan.FromSeconds(10);

        private static readonly TimeSpan Interval =
            TimeSpan.FromMinutes(1);

        private const int CleanupEveryTicks = 30;

        private int _tick;

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<MediaDeletionRecoveryService> _logger;

        public MediaDeletionRecoveryService(
            IServiceScopeFactory scopeFactory,
            ILogger<MediaDeletionRecoveryService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(
            CancellationToken stoppingToken)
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
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
            }
        }

        private async Task RecoverAsync(
            CancellationToken cancellationToken)
        {
            await using var scope = _scopeFactory.CreateAsyncScope();

            var mediaService = scope.ServiceProvider
                .GetRequiredService<IMediaService>();

            try
            {
                var recoveredUploads = await mediaService
                    .RecoverPendingUploadsAsync(cancellationToken);

                if (recoveredUploads > 0)
                {
                    _logger.LogInformation(
                        "{Count} آپلود ناقص بازیابی و پاک‌سازی شد.",
                        recoveredUploads);
                }
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "بازیابی آپلودهای ناقص ناموفق بود.");
            }

            try
            {
                var recoveredDeletions = await mediaService
                    .RecoverPendingDeletionsAsync(cancellationToken);

                if (recoveredDeletions > 0)
                {
                    _logger.LogInformation(
                        "{Count} رسانه نیمه‌حذف‌شده پاک‌سازی شد.",
                        recoveredDeletions);
                }
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "بازیابی حذف‌های ناقص ناموفق بود.");
            }

            if (_tick++ % CleanupEveryTicks != 0)
            {
                return;
            }

            try
            {
                var settings = scope.ServiceProvider.GetRequiredService<ISettingService>();

                var hours = await settings.GetValueAsync(SettingKeys.UnusedMediaRetentionHours, cancellationToken);

                if (hours > 0)
                {
                    var cleaned = await mediaService.CleanupUnusedAsync(TimeSpan.FromHours(hours), cancellationToken);

                    if (cleaned > 0)
                    {
                        _logger.LogInformation(
                            "{Count} رسانه‌ی بی‌استفاده پاک‌سازی شد.",
                            cleaned);
                    }
                }
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "پاک‌سازی رسانه‌های بی‌استفاده ناموفق بود.");
            }
        }
    }
}