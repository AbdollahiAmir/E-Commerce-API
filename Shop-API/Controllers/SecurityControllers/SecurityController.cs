using Microsoft.AspNetCore.Mvc;
using Shop_API.Authorization;
using Shop_API.Constants;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.DTOs.SecurityDTOs;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.ProductHelpers;
using Shop_API.Logics.IServices.IAuthServices;
using Shop_API.Logics.IServices.ISecurityServices;

namespace Shop_API.Controllers.SecurityControllers
{
    [Route("api/admin/security")]
    [ApiController]
    public class SecurityController : ControllerBase
    {
        private readonly ISecurityService _service;

        public SecurityController(ISecurityService service) => _service = service;

        [HttpGet("audit/actions")]
        [HasPermission(Permissions.Security.View)]
        public ActionResult<IReadOnlyList<AuditActionDto>> GetAuditActions()
            => Ok(_service.GetAuditActions());

        [HttpGet("audit")]
        [HasPermission(Permissions.Security.View)]
        public async Task<ActionResult<PagedResult<AuditLogDto>>> GetAuditLogs([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? targetType = null, [FromQuery] int? targetId = null, [FromQuery] int? actorId = null, [FromQuery] string? action = null, [FromQuery] string? search = null, [FromQuery] DateTime? from = null, [FromQuery] DateTime? to = null, CancellationToken cancellationToken = default)
            => Ok(await _service.GetAuditLogsAsync(page, pageSize, targetType, targetId, actorId, action, search, from, to, cancellationToken));

        [HttpGet("login-attempts")]
        [HasPermission(Permissions.Security.View)]
        public async Task<ActionResult<PagedResult<LoginAttemptDto>>> GetLoginAttempts([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] int? userId = null, [FromQuery] string? phone = null, [FromQuery] string? outcome = null, [FromQuery] string? ip = null, [FromQuery] DateTime? from = null, [FromQuery] DateTime? to = null, CancellationToken cancellationToken = default)
            => Ok(await _service.GetLoginAttemptsAsync(page, pageSize, userId, phone, outcome, ip, from, to, cancellationToken));

        [HttpGet("sessions")]
        [HasPermission(Permissions.Security.View)]
        public async Task<ActionResult<PagedResult<ActiveSessionDto>>> GetSessions([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] int? userId = null, [FromQuery] string? search = null, CancellationToken cancellationToken = default)
        {
            Guid? current = Guid.TryParse(User.FindFirst("sid")?.Value, out var sid) ? sid : null;

            return Ok(await _service.GetSessionsAsync(page, pageSize, userId, search, current, cancellationToken));
        }

        [HttpDelete("sessions/{sessionId:guid}")]
        [HasPermission(Permissions.Security.Sessions)]
        public async Task<IActionResult> RevokeSession(Guid sessionId, CancellationToken cancellationToken)
        {
            await _service.RevokeSessionAsync(User.GetUserId(), sessionId, cancellationToken);

            return NoContent();
        }

        [HttpDelete("users/{userId:int}/sessions")]
        [HasPermission(Permissions.Security.Sessions)]
        public async Task<ActionResult<RevokeSessionsResultDto>> RevokeUserSessions(int userId, CancellationToken cancellationToken)
            => Ok(await _service.RevokeUserSessionsAsync(User.GetUserId(), userId, cancellationToken));
    }
}
