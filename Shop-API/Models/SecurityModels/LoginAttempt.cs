namespace Shop_API.Models.SecurityModels
{
    public class LoginAttempt
    {
        public long Id { get; set; }

        public DateTime OccurredAt { get; set; } = DateTime.UtcNow;

        public int? UserId { get; set; }

        public string PhoneNumber { get; set; } = null!;

        public LoginOutcome Outcome { get; set; }

        public string? IpAddress { get; set; }

        public string? UserAgent { get; set; }

        public Guid? SessionId { get; set; }
    }
}
