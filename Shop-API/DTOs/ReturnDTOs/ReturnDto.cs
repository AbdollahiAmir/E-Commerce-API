using System.ComponentModel.DataAnnotations;
using Shop_API.Models.OrderModels;

namespace Shop_API.DTOs.ReturnDTOs
{
    public class ReturnDto
    {
        public int Id { get; set; }

        public int OrderId { get; set; }

        public int UserId { get; set; }

        public ReturnStatus Status { get; set; }

        public string Reason { get; set; } = null!;

        public string? AdminNote { get; set; }

        public decimal ItemsValue { get; set; }

        public decimal ShippingCost { get; set; }

        public decimal? MaxRefundAmount { get; set; }

        public decimal? RefundAmount { get; set; }

        public string? RefundReference { get; set; }

        public int? ClosedByUserId { get; set; }

        public string? ClosedByName { get; set; }

        public DateTime? ClosedAt { get; set; }

        public int? ReviewedByUserId { get; set; }

        public string? ReviewedByName { get; set; }

        public DateTime? ReviewedAt { get; set; }

        public int? ReceivedByUserId { get; set; }

        public string? ReceivedByName { get; set; }

        public DateTime? ReceivedAt { get; set; }

        public int? RefundedByUserId { get; set; }

        public string? RefundedByName { get; set; }

        public DateTime? RefundedAt { get; set; }

        public DateTime CreatedAt { get; set; }

        public List<ReturnItemDto> Items { get; set; } = [];

        public byte[] RowVersion { get; set; } = null!;
    }
}
