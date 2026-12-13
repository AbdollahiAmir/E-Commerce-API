namespace Shop_API.Models.PageModels
{
    public class ContactMessage
    {
        public int Id { get; set; }

        public string Name { get; set; } = null!;

        public string? PhoneNumber { get; set; }

        public string? Email { get; set; }

        public string? Subject { get; set; }

        public string Message { get; set; } = null!;

        public string? IpAddress { get; set; }

        public string? UserAgent { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public bool IsRead { get; set; }

        public DateTime? ReadAt { get; set; }

        public int? ReadByUserId { get; set; }
    }
}
