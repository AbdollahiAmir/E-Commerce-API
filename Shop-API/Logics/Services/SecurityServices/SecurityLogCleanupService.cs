using Microsoft.EntityFrameworkCore;
using Shop_API.Constants;
using Shop_API.Data;
using Shop_API.Logics.IServices.ISettingServices;

namespace Shop_API.Logics.Services.SecurityServices
{
    public class SecurityLogCleanupService : BackgroundService
    {
        private const int BatchSize = 1000;

        private static readonly TimeSpan InitialDelay = TimeSpan.FromMinutes(3);
        private static readonly TimeSpan Interval = TimeSpan.FromHours(12);

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<SecurityLogCleanupService> _logger;

        public SecurityLogCleanupService(IServiceScopeFactory scopeFactory, ILogger<SecurityLogCleanupService> logger)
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

                var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                var settings = scope.ServiceProvider.GetRequiredService<ISettingService>();

                var loginDays = await settings.GetValueAsync(SettingKeys.LoginHistoryRetentionDays, cancellationToken);

                var auditDays = await settings.GetValueAsync(SettingKeys.AuditRetentionDays, cancellationToken);

                var loginCutoff = DateTime.UtcNow.AddDays(-loginDays);

                var removedLogins = 0;

                while (true)
                {
                    var ids = await context.LoginAttempts
                        .Where(a => a.OccurredAt < loginCutoff)
                        .Select(a => a.Id)
                        .Take(BatchSize)
                        .ToListAsync(cancellationToken);

                    if (ids.Count == 0)
                    {
                        break;
                    }

                    removedLogins += await context.LoginAttempts
                        .Where(a => ids.Contains(a.Id))
                        .ExecuteDeleteAsync(cancellationToken);
                }

                var removedAudits = 0;

                if (auditDays > 0)
                {
                    var auditCutoff = DateTime.UtcNow.AddDays(-auditDays);

                    while (true)
                    {
                        var ids = await context.AuditLogs
                            .Where(a => a.OccurredAt < auditCutoff)
                            .Select(a => a.Id)
                            .Take(BatchSize)
                            .ToListAsync(cancellationToken);

                        if (ids.Count == 0)
                        {
                            break;
                        }

                        removedAudits += await context.AuditLogs
                            .Where(a => ids.Contains(a.Id))
                            .ExecuteDeleteAsync(cancellationToken);
                    }
                }

                if (removedLogins > 0 || removedAudits > 0)
                {
                    _logger.LogInformation("{Logins} تلاش ورود و {Audits} رکورد تغییرات قدیمی پاک‌سازی شد.", removedLogins, removedAudits);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "پاک‌سازی تاریخچه‌ی امنیتی ناموفق بود.");
            }
        }
    }
}
