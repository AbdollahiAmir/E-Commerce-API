using System.ComponentModel.DataAnnotations;
using Shop_API.Models.OrderModels;

namespace Shop_API.DTOs.OrderDTOs
{
    public class CheckoutPreviewDto
    {
        public decimal ItemsTotal { get; set; }

        public decimal ShippingCost { get; set; }

        public decimal Total { get; set; }

        public string? DiscountCode { get; set; }

        public decimal DiscountAmount { get; set; }
    }

    public class CreateOrderDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "نشانی معتبر نیست.")]
        public int AddressId { get; set; }

        [Required(ErrorMessage = "مبلغ نهایی (expectedTotal) الزامی است.")]
        public decimal? ExpectedTotal { get; set; }

        [StringLength(32, ErrorMessage = "کد تخفیف معتبر نیست.")]
        public string? DiscountCode { get; set; }
    }

    public class OrderSearchDto
    {
        public int? OrderId { get; set; }

        [StringLength(20, ErrorMessage = "شماره موبایل معتبر نیست.")]
        public string? ReceiverPhone { get; set; }

        [StringLength(100, ErrorMessage = "کد رهگیری نباید بیشتر از ۱۰۰ کاراکتر باشد.")]
        public string? TrackingCode { get; set; }

        public DateTimeOffset? From { get; set; }

        public DateTimeOffset? To { get; set; }
    }

    public class OrderListDto
    {
        public int Id { get; set; }

        public int UserId { get; set; }

        public OrderStatus Status { get; set; }

        public decimal Total { get; set; }

        public string ReceiverName { get; set; } = null!;

        public int ItemCount { get; set; }

        public bool RefundRequired { get; set; }

        public DateTime CreatedAt { get; set; }
    }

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

    public class OrderItemDto
    {
        public int Id { get; set; }

        public int? VariantId { get; set; }

        public int ProductId { get; set; }

        public string ProductName { get; set; } = null!;

        public string Sku { get; set; } = null!;

        public string? VariantTitle { get; set; }

        public decimal UnitPrice { get; set; }

        public decimal DiscountAmount { get; set; }

        public int Quantity { get; set; }
    }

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

    public class OrderStatusHistoryDto
    {
        public OrderStatus? FromStatus { get; set; }

        public OrderStatus ToStatus { get; set; }

        public int? ChangedByUserId { get; set; }

        public string? ChangedByName { get; set; }

        public string? Note { get; set; }

        public DateTime CreatedAt { get; set; }
    }

    public class MarkRefundedDto
    {
        [Required(ErrorMessage = "شماره پیگیری بازگشت وجه الزامی است.")]
        [StringLength(100, ErrorMessage = "شماره پیگیری نباید بیشتر از ۱۰۰ کاراکتر باشد.")]
        public string Reference { get; set; } = null!;
    }

    public class EditOrderStatusDto
    {
        [Required(ErrorMessage = "وضعیت الزامی است.")]
        [EnumDataType(typeof(OrderStatus), ErrorMessage = "وضعیت معتبر نیست.")]
        public OrderStatus? Status { get; set; }

        [StringLength(100, ErrorMessage = "کد رهگیری نباید بیشتر از ۱۰۰ کاراکتر باشد.")]
        public string? TrackingCode { get; set; }

        [StringLength(500, ErrorMessage = "توضیح نباید بیشتر از ۵۰۰ کاراکتر باشد.")]
        public string? Note { get; set; }

        [Required(ErrorMessage = "نسخه‌ی رکورد (rowVersion) الزامی است.")]
        public byte[] RowVersion { get; set; } = null!;
    }

    public class EditTrackingCodeDto
    {
        [Required(ErrorMessage = "کد رهگیری الزامی است.")]
        [StringLength(100, ErrorMessage = "کد رهگیری نباید بیشتر از ۱۰۰ کاراکتر باشد.")]
        public string TrackingCode { get; set; } = null!;

        [Required(ErrorMessage = "نسخه‌ی رکورد (rowVersion) الزامی است.")]
        public byte[] RowVersion { get; set; } = null!;
    }

    public class StartPaymentDto
    {
        public string? PaymentUrl { get; set; }
    }

    public class PaymentResultDto
    {
        public int OrderId { get; set; }

        public string Result { get; set; } = null!;

        public long? RefId { get; set; }
    }
}