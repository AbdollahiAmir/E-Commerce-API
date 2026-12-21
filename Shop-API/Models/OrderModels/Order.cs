using Shop_API.Models.PaymentModels;
using Shop_API.Models.ReturnModels;

namespace Shop_API.Models.OrderModels
{
    public class Order
    {
        public int Id { get; set; }

        public int UserId { get; set; }

        public OrderStatus Status { get; set; }

        public bool IsDigitalOnly { get; set; }

        public decimal ItemsTotal { get; set; }

        public decimal DiscountAmount { get; set; }

        public int? DiscountId { get; set; }

        public string? DiscountCode { get; set; }

        public decimal ShippingCost { get; set; }

        public decimal Total { get; set; }

        public string ReceiverName { get; set; } = null!;

        public string ReceiverPhone { get; set; } = null!;

        public string ProvinceName { get; set; } = null!;

        public string CityName { get; set; } = null!;

        public string PostalCode { get; set; } = null!;

        public string AddressLine { get; set; } = null!;

        public string? TrackingCode { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime ExpiresAt { get; set; }

        public DateTime? PaidAt { get; set; }

        public DateTime? DeliveredAt { get; set; }

        public DateTime? ReturnDeadline { get; set; }

        public DateTime? UpdatedAt { get; set; }

        public byte[] RowVersion { get; set; } = null!;

        public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();

        public ICollection<ReturnRequest> Returns { get; set; } = new List<ReturnRequest>();

        public ICollection<Payment> Payments { get; set; } = new List<Payment>();

        public ICollection<OrderStatusHistory> History { get; set; } = new List<OrderStatusHistory>();
    }
}