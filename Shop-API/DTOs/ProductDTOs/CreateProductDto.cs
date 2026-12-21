using Shop_API.DTOs.VariantDTOs;
using Shop_API.Models.ProductModels;
using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.ProductDTOs
{
    public class CreateProductDto
    {
        [Required(ErrorMessage = "نام محصول الزامی است.")]
        [StringLength(200, ErrorMessage = "نام محصول نباید بیشتر از ۲۰۰ کاراکتر باشد.")]
        public string Name { get; set; } = null!;

        [StringLength(250, ErrorMessage = "نشانی (Slug) نباید بیشتر از ۲۵۰ کاراکتر باشد.")]
        public string? Slug { get; set; }

        [StringLength(2000, ErrorMessage = "توضیحات نباید بیشتر از ۲۰۰۰ کاراکتر باشد.")]
        public string? Description { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "شناسه‌ی برند معتبر نیست.")]
        public int? BrandId { get; set; }

        [Required(ErrorMessage = "حداقل یک دسته‌بندی باید انتخاب شود.")]
        [MinLength(1, ErrorMessage = "حداقل یک دسته‌بندی باید انتخاب شود.")]
        [MaxLength(10, ErrorMessage = "هر محصول حداکثر می‌تواند در ۱۰ دسته‌بندی باشد.")]
        public List<int> CategoryIds { get; set; } = [];

        public bool IsActive { get; set; }

        public ProductType Type { get; set; }

        [StringLength(100, ErrorMessage = "SKU نباید بیشتر از ۱۰۰ کاراکتر باشد.")]
        public string? Sku { get; set; }

        [Range(0d, 1000000000000d, ErrorMessage = "قیمت باید بین صفر و یک تریلیون باشد.")]
        public decimal? Price { get; set; }

        [Range(0d, 1000000000000d, ErrorMessage = "قیمت تمام‌شده باید بین صفر و یک تریلیون باشد.")]
        public decimal? CostPrice { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "موجودی نمی‌تواند منفی باشد.")]
        public int StockQuantity { get; set; }

        [Range(0, 1000, ErrorMessage = "تعداد دفعات دانلود باید بین ۰ تا ۱۰۰۰ باشد.")]
        public int? DownloadLimit { get; set; }

        [Range(0, 3650, ErrorMessage = "مدت اعتبار دانلود باید بین ۰ تا ۳۶۵۰ روز باشد.")]
        public int? DownloadExpiryDays { get; set; }

        [MaxLength(100, ErrorMessage = "هر محصول حداکثر می‌تواند ۱۰۰ نوع داشته باشد.")]
        public List<CreateVariantDto>? Variants { get; set; }
    }
}
