using System.ComponentModel.DataAnnotations;
using Shop_API.Models.OrderModels;

namespace Shop_API.DTOs.OrderDTOs
{
    public class PaymentDto
    {
        public int Id { get; set; }

        public PaymentStatus Status { get; set; }

        public long Amount { get; set; }

        public long? RefId { get; set; }

        public string? CardPan { get; set; }

        public DateTime CreatedAt { get; set; }

        public int? RefundedByUserId { get; set; }

        public string? RefundedByName { get; set; }

        public DateTime? RefundedAt { get; set; }

        public string? RefundReference { get; set; }
    }
}
