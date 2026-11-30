
using Shop_API.Logics.IServices.IMediaServices;

namespace Shop_API.Logics.Services.MediaServices
{
    public class MediaDeletionRecoveryService : BackgroundService
    {
        private static readonly TimeSpan InitialDelay = TimeSpan.FromSeconds(10);
        private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<MediaDeletionRecoveryService> _logger;

        public MediaDeletionRecoveryService(
            IServiceScopeFactory scopeFactory,
            ILogger<MediaDeletionRecoveryService> logger)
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

        private async Task RecoverAsync(CancellationToken cancellationToken)
        {
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();

                var mediaService = scope.ServiceProvider
                    .GetRequiredService<IMediaService>();

                var recovered = await mediaService
                    .RecoverPendingDeletionsAsync(cancellationToken);

                if (recovered > 0)
                {
                    _logger.LogInformation(
                        "{Count} رسانه نیمه‌حذف‌شده بازیابی و پاک‌سازی شد.",
                        recovered);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "اجرای سرویس بازیابی حذف رسانه‌ها ناموفق بود.");
            }
        }
    }
}
