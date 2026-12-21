using Shop_API.Models.OrderModels;

namespace Shop_API.Models.ReturnModels
{
    public class ReturnRequest
    {
        public int Id { get; set; }

        public int OrderId { get; set; }

        public Order Order { get; set; } = null!;

        public ReturnStatus Status { get; set; }

        public string Reason { get; set; } = null!;

        public string? AdminNote { get; set; }

        public int? ReviewedByUserId { get; set; }

        public DateTime? ReviewedAt { get; set; }

        public int? ReceivedByUserId { get; set; }

        public DateTime? ReceivedAt { get; set; }

        public int? ClosedByUserId { get; set; }

        public DateTime? ClosedAt { get; set; }

        public decimal? RefundAmount { get; set; }

        public string? RefundReference { get; set; }

        public int? RefundedByUserId { get; set; }

        public DateTime? RefundedAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public byte[] RowVersion { get; set; } = null!;

        public ICollection<ReturnItem> Items { get; set; } = new List<ReturnItem>();
    }
}