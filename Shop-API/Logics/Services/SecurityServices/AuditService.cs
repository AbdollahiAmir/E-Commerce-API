using Microsoft.EntityFrameworkCore;
using Shop_API.Data;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.ProductHelpers;
using Shop_API.Logics.IServices.IAuthServices;
using Shop_API.Logics.IServices.ISecurityServices;
using Shop_API.Models.SecurityModels;
using System.Text.Json;

namespace Shop_API.Logics.Services.SecurityServices
{
    public class AuditService : IAuditService
    {
        private const int MaxNameLength = 200;
        private const int MaxSummaryLength = 500;

        private readonly AppDbContext _context;
        private readonly IHttpContextAccessor _accessor;
        private readonly ICurrentUser _currentUser;
        private readonly ILogger<AuditService> _logger;

        public AuditService(AppDbContext context, IHttpContextAccessor accessor, ICurrentUser currentUser, ILogger<AuditService> logger)
        {
            _context = context;
            _accessor = accessor;
            _currentUser = currentUser;
            _logger = logger;
        }

        private static string? Trim(string? value, int max)
        {
            if (string.IsNullOrEmpty(value))
            {
                return value;
            }

            return value.Length > max ? value[..max] : value;
        }

        public async Task RecordAsync(AuditTargetType targetType, int? targetId, string? targetName, string action, string summary, IReadOnlyList<AuditChange>? changes = null, int? actorUserId = null, CancellationToken cancellationToken = default)
        {
            var actorId = actorUserId ?? _currentUser.UserId;

            string? actorName = null;

            if (actorId.HasValue)
            {
                actorName = await _context.Users
                    .AsNoTracking()
                    .Where(u => u.Id == actorId.Value)
                    .Select(u => u.FullName)
                    .FirstOrDefaultAsync(cancellationToken);
            }

            _context.AuditLogs.Add(new AuditLog
            {
                OccurredAt = DateTime.UtcNow,
                ActorUserId = actorId,
                ActorName = Trim(actorName, MaxNameLength),
                TargetType = targetType,
                TargetId = targetId,
                TargetName = Trim(targetName, MaxNameLength),
                Action = action,
                Summary = Trim(summary, MaxSummaryLength)!,
                Changes = changes is { Count: > 0 } ? JsonSerializer.Serialize(changes) : null,
                IpAddress = ClientInfoHelper.Ip(_accessor.HttpContext)
            });

            await _context.SaveChangesAsync(cancellationToken);
        }

        public void StageLoginAttempt(int? userId, string phoneNumber, LoginOutcome outcome, Guid? sessionId)
        {
            var http = _accessor.HttpContext;

            _context.LoginAttempts.Add(new LoginAttempt
            {
                OccurredAt = DateTime.UtcNow,
                UserId = userId,
                PhoneNumber = Trim(phoneNumber, 20)!,
                Outcome = outcome,
                IpAddress = ClientInfoHelper.Ip(http),
                UserAgent = ClientInfoHelper.UserAgent(http),
                SessionId = sessionId
            });
        }

        public async Task RecordLoginAttemptAsync(int? userId, string phoneNumber, LoginOutcome outcome)
        {
            try
            {
                StageLoginAttempt(userId, phoneNumber, outcome, null);

                await _context.SaveChangesAsync(CancellationToken.None);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "ثبت تلاش ورود ناموفق شد.");
            }
        }
    }
}
