using Shop_API.Models.SecurityModels;

namespace Shop_API.Logics.IServices.ISecurityServices
{
    public interface IAuditService
    {
        Task RecordAsync(AuditTargetType targetType, int? targetId, string? targetName, string action, string summary, IReadOnlyList<AuditChange>? changes = null, int? actorUserId = null, CancellationToken cancellationToken = default);

        void StageLoginAttempt(int? userId, string phoneNumber, LoginOutcome outcome, Guid? sessionId);

        Task RecordLoginAttemptAsync(int? userId, string phoneNumber, LoginOutcome outcome);
    }
}
