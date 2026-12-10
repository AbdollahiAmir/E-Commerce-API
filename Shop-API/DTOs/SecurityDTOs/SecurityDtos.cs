namespace Shop_API.DTOs.SecurityDTOs
{
    public class AuditChangeDto
    {
        public string Field { get; set; } = null!;

        public string? Old { get; set; }

        public string? New { get; set; }
    }

    public class AuditActionDto
    {
        public string Key { get; set; } = null!;

        public string DisplayName { get; set; } = null!;
    }

    public class AuditLogDto
    {
        public long Id { get; set; }

        public DateTime OccurredAt { get; set; }

        public int? ActorUserId { get; set; }

        public string? ActorName { get; set; }

        public string TargetType { get; set; } = null!;

        public int? TargetId { get; set; }

        public string? TargetName { get; set; }

        public string Action { get; set; } = null!;

        public string ActionDisplay { get; set; } = null!;

        public string Summary { get; set; } = null!;

        public List<AuditChangeDto> Changes { get; set; } = [];

        public string? IpAddress { get; set; }
    }

    public class LoginAttemptDto
    {
        public long Id { get; set; }

        public DateTime OccurredAt { get; set; }

        public int? UserId { get; set; }

        public string? UserName { get; set; }

        public string PhoneNumber { get; set; } = null!;

        public string Outcome { get; set; } = null!;

        public string OutcomeDisplay { get; set; } = null!;

        public bool IsSuccess { get; set; }

        public string? IpAddress { get; set; }

        public string? UserAgent { get; set; }

        public string Device { get; set; } = null!;
    }

    public class ActiveSessionDto
    {
        public Guid SessionId { get; set; }

        public int UserId { get; set; }

        public string UserName { get; set; } = null!;

        public string? PhoneNumber { get; set; }

        public DateTime StartedAt { get; set; }

        public DateTime LastActiveAt { get; set; }

        public DateTime ExpiresAt { get; set; }

        public string? IpAddress { get; set; }

        public string? UserAgent { get; set; }

        public string Device { get; set; } = null!;

        public bool IsCurrent { get; set; }
    }

    public class RevokeSessionsResultDto
    {
        public int RevokedSessions { get; set; }
    }
}
