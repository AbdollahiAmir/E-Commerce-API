using Shop_API.DTOs.MediaDTOs;
using Shop_API.DTOs.SecurityDTOs;

namespace Shop_API.Logics.IServices.ISecurityServices
{
    public interface ISecurityService
    {
        IReadOnlyList<AuditActionDto> GetAuditActions();

        Task<PagedResult<AuditLogDto>> GetAuditLogsAsync(int page, int pageSize, string? targetType, int? targetId, int? actorId, string? action, string? search, DateTime? from, DateTime? to, CancellationToken cancellationToken = default);

        Task<PagedResult<LoginAttemptDto>> GetLoginAttemptsAsync(int page, int pageSize, int? userId, string? phone, string? outcome, string? ip, DateTime? from, DateTime? to, CancellationToken cancellationToken = default);

        Task<PagedResult<ActiveSessionDto>> GetSessionsAsync(int page, int pageSize, int? userId, string? search, Guid? currentSessionId, CancellationToken cancellationToken = default);

        Task RevokeSessionAsync(int actorId, Guid sessionId, CancellationToken cancellationToken = default);

        Task<RevokeSessionsResultDto> RevokeUserSessionsAsync(int actorId, int userId, CancellationToken cancellationToken = default);
    }
}
