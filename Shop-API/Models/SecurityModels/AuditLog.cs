namespace Shop_API.Models.SecurityModels
{
    public class AuditLog
    {
        public long Id { get; set; }

        public DateTime OccurredAt { get; set; } = DateTime.UtcNow;

        public int? ActorUserId { get; set; }

        public string? ActorName { get; set; }

        public AuditTargetType TargetType { get; set; }

        public int? TargetId { get; set; }

        public string? TargetName { get; set; }

        public string Action { get; set; } = null!;

        public string Summary { get; set; } = null!;

        public string? Changes { get; set; }

        public string? IpAddress { get; set; }
    }
}
