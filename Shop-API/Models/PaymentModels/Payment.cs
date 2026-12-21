using Shop_API.Models.OrderModels;

namespace Shop_API.Models.PaymentModels
{
    public class Payment
    {
        public int Id { get; set; }

        public int OrderId { get; set; }

        public Order Order { get; set; } = null!;

        public string Authority { get; set; } = null!;

        public long Amount { get; set; }

        public PaymentStatus Status { get; set; }

        public long? RefId { get; set; }

        public string? CardPan { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? VerifiedAt { get; set; }

        public DateTime NextCheckAt { get; set; } = DateTime.UtcNow;

        public int CheckCount { get; set; }

        public int? RefundedByUserId { get; set; }

        public DateTime? RefundedAt { get; set; }

        public string? RefundReference { get; set; }

        public byte[] RowVersion { get; set; } = null!;
    }
}