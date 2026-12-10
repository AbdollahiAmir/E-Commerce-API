using Shop_API.Models.DiscountModels;
using System.ComponentModel.DataAnnotations;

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

        [MaxLength(500, ErrorMessage = "تعداد دسته‌بندی‌های انتخاب‌شده بیش از حد مجاز است.")]
        public List<int>? CategoryIds { get; set; }

        [MaxLength(500, ErrorMessage = "تعداد برندهای انتخاب‌شده بیش از حد مجاز است.")]
        public List<int>? BrandIds { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
