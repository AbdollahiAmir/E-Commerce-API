using System.ComponentModel.DataAnnotations;
using Shop_API.Models.OrderModels;

namespace Shop_API.DTOs.ReturnDTOs
{
    public class CreateReturnDto
    {
        [Required(ErrorMessage = "دلیل مرجوعی الزامی است.")]
        [StringLength(500, MinimumLength = 5, ErrorMessage = "دلیل مرجوعی باید بین ۵ تا ۵۰۰ کاراکتر باشد.")]
        public string Reason { get; set; } = null!;

        [Required(ErrorMessage = "اقلام مرجوعی الزامی است.")]
        [MinLength(1, ErrorMessage = "حداقل یک قلم را انتخاب کنید.")]
        [MaxLength(50, ErrorMessage = "تعداد اقلام مرجوعی بیش از حد مجاز است.")]
        public List<CreateReturnItemDto> Items { get; set; } = null!;
    }

    public class CreateReturnItemDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "قلم سفارش معتبر نیست.")]
        public int OrderItemId { get; set; }

        [Range(1, 100, ErrorMessage = "تعداد باید بین ۱ تا ۱۰۰ باشد.")]
        public int Quantity { get; set; }
    }

    public class ApproveReturnDto
    {
        [StringLength(500, ErrorMessage = "توضیح نباید بیشتر از ۵۰۰ کاراکتر باشد.")]
        public string? Note { get; set; }

        [Required(ErrorMessage = "نسخه‌ی رکورد (rowVersion) الزامی است.")]
        public byte[] RowVersion { get; set; } = null!;
    }

    public class RejectReturnDto
    {
        [Required(ErrorMessage = "دلیل رد درخواست الزامی است.")]
        [StringLength(500, ErrorMessage = "توضیح نباید بیشتر از ۵۰۰ کاراکتر باشد.")]
        public string Note { get; set; } = null!;

        [Required(ErrorMessage = "نسخه‌ی رکورد (rowVersion) الزامی است.")]
        public byte[] RowVersion { get; set; } = null!;
    }

    public class CloseReturnDto
    {
        [Required(ErrorMessage = "دلیل بستن درخواست الزامی است.")]
        [StringLength(500, ErrorMessage = "توضیح نباید بیشتر از ۵۰۰ کاراکتر باشد.")]
        public string Note { get; set; } = null!;

        [Required(ErrorMessage = "نسخه‌ی رکورد (rowVersion) الزامی است.")]
        public byte[] RowVersion { get; set; } = null!;
    }

    public class ReceiveReturnDto
    {
        public List<int> RestockOrderItemIds { get; set; } = [];

        [Required(ErrorMessage = "نسخه‌ی رکورد (rowVersion) الزامی است.")]
        public byte[] RowVersion { get; set; } = null!;
    }

    public class RefundReturnDto
    {
        [Required(ErrorMessage = "مبلغ بازگشتی الزامی است.")]
        public decimal? Amount { get; set; }

        [Required(ErrorMessage = "شماره پیگیری بازگشت وجه الزامی است.")]
        [StringLength(100, ErrorMessage = "شماره پیگیری نباید بیشتر از ۱۰۰ کاراکتر باشد.")]
        public string Reference { get; set; } = null!;

        [Required(ErrorMessage = "نسخه‌ی رکورد (rowVersion) الزامی است.")]
        public byte[] RowVersion { get; set; } = null!;
    }

    public class ReturnListDto
    {
        public int Id { get; set; }

        public int OrderId { get; set; }

        public int UserId { get; set; }

        public ReturnStatus Status { get; set; }

        public int ItemCount { get; set; }

        public decimal? RefundAmount { get; set; }

        public DateTime CreatedAt { get; set; }
    }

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

    public class ReturnItemDto
    {
        public int OrderItemId { get; set; }

        public string ProductName { get; set; } = null!;

        public string Sku { get; set; } = null!;

        public string? VariantTitle { get; set; }

        public decimal UnitPrice { get; set; }

        public decimal NetValue { get; set; }

        public int Quantity { get; set; }

        public bool Restocked { get; set; }
    }
}