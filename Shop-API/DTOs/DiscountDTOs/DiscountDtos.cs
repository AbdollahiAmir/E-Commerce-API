using System.ComponentModel.DataAnnotations;
using Shop_API.Models.DiscountModels;
using Shop_API.Models.OrderModels;

namespace Shop_API.DTOs.DiscountDTOs
{
    public class SaveDiscountDto
    {
        [Required(ErrorMessage = "کد تخفیف الزامی است.")]
        [StringLength(32, MinimumLength = 3, ErrorMessage = "کد تخفیف باید بین ۳ تا ۳۲ کاراکتر باشد.")]
        public string Code { get; set; } = null!;

        [StringLength(200, ErrorMessage = "توضیح نباید بیشتر از ۲۰۰ کاراکتر باشد.")]
        public string? Description { get; set; }

        [Required(ErrorMessage = "نوع تخفیف الزامی است.")]
        public DiscountType? Type { get; set; }

        [Required(ErrorMessage = "مقدار تخفیف الزامی است.")]
        public decimal? Value { get; set; }

        public decimal? MaxDiscountAmount { get; set; }

        public decimal? MinItemsTotal { get; set; }

        public DateTimeOffset? StartsAt { get; set; }

        public DateTimeOffset? EndsAt { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "سقف کل استفاده باید حداقل ۱ باشد.")]
        public int? TotalUsageLimit { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "سقف استفاده‌ی هر کاربر باید حداقل ۱ باشد.")]
        public int? PerUserLimit { get; set; }

        [Required(ErrorMessage = "گروه کاربران الزامی است.")]
        public DiscountAudience? Audience { get; set; }

        [Required(ErrorMessage = "محدوده‌ی محصولات الزامی است.")]
        public DiscountProductScope? ProductScope { get; set; }

        [MaxLength(1000, ErrorMessage = "تعداد کاربران انتخاب‌شده بیش از حد مجاز است.")]
        public List<int>? UserIds { get; set; }

        [MaxLength(1000, ErrorMessage = "تعداد محصولات انتخاب‌شده بیش از حد مجاز است.")]
        public List<int>? ProductIds { get; set; }

        public bool IsActive { get; set; } = true;
    }

    public class EditDiscountDto : SaveDiscountDto
    {
        [Required(ErrorMessage = "نسخه‌ی رکورد (rowVersion) الزامی است.")]
        public byte[] RowVersion { get; set; } = null!;
    }

    public class DiscountListDto
    {
        public int Id { get; set; }

        public string Code { get; set; } = null!;

        public string? Description { get; set; }

        public DiscountType Type { get; set; }

        public decimal Value { get; set; }

        public DiscountAudience Audience { get; set; }

        public DiscountProductScope ProductScope { get; set; }

        public bool IsActive { get; set; }

        public DateTime? StartsAt { get; set; }

        public DateTime? EndsAt { get; set; }

        public int UsedCount { get; set; }

        public int? TotalUsageLimit { get; set; }

        public DateTime CreatedAt { get; set; }
    }

    public class DiscountDto : DiscountListDto
    {
        public decimal? MaxDiscountAmount { get; set; }

        public decimal? MinItemsTotal { get; set; }

        public int? PerUserLimit { get; set; }

        public int? CreatedByUserId { get; set; }

        public string? CreatedByName { get; set; }

        public DateTime? UpdatedAt { get; set; }

        public List<DiscountProductDto> Products { get; set; } = [];

        public List<DiscountUserDto> Users { get; set; } = [];

        public byte[] RowVersion { get; set; } = null!;
    }

    public class DiscountProductDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = null!;
    }

    public class DiscountUserDto
    {
        public int Id { get; set; }

        public string FullName { get; set; } = null!;

        public string? PhoneNumber { get; set; }
    }

    public class CustomerLookupDto
    {
        public int Id { get; set; }

        public string FullName { get; set; } = null!;

        public string? PhoneNumber { get; set; }
    }

    public class DiscountUsageDto
    {
        public int OrderId { get; set; }

        public int UserId { get; set; }

        public OrderStatus Status { get; set; }

        public decimal DiscountAmount { get; set; }

        public decimal Total { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
