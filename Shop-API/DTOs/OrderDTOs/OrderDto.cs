using System.ComponentModel.DataAnnotations;
using Shop_API.Models.OrderModels;

namespace Shop_API.DTOs.OrderDTOs
{
    public class OrderDto
    {
        public int Id { get; set; }

        public int UserId { get; set; }

        public OrderStatus Status { get; set; }

        public decimal ItemsTotal { get; set; }

        public decimal ShippingCost { get; set; }

        public decimal Total { get; set; }

        public string? DiscountCode { get; set; }

        public decimal DiscountAmount { get; set; }

        public string ReceiverName { get; set; } = null!;

        public string ReceiverPhone { get; set; } = null!;

        public string ProvinceName { get; set; } = null!;

        public string CityName { get; set; } = null!;

        public string PostalCode { get; set; } = null!;

        public string AddressLine { get; set; } = null!;

        public string? TrackingCode { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime ExpiresAt { get; set; }

        public DateTime? PaidAt { get; set; }

        public DateTime? DeliveredAt { get; set; }

        public DateTime? ReturnDeadline { get; set; }

        public List<OrderItemDto> Items { get; set; } = [];

        public List<PaymentDto> Payments { get; set; } = [];

        public List<OrderStatusHistoryDto> History { get; set; } = [];

        public byte[] RowVersion { get; set; } = null!;
    }
}
