using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.ProductDTOs
{
    public class EditProductDto
    {
        [StringLength(200, ErrorMessage = "نام محصول نباید بیشتر از ۲۰۰ کاراکتر باشد.")]
        public string? Name { get; set; }

        [StringLength(250, ErrorMessage = "نشانی (Slug) نباید بیشتر از ۲۵۰ کاراکتر باشد.")]
        public string? Slug { get; set; }

        [StringLength(2000, ErrorMessage = "توضیحات نباید بیشتر از ۲۰۰۰ کاراکتر باشد.")]
        public string? Description { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "شناسه‌ی برند معتبر نیست.")]
        public int? BrandId { get; set; }

        public bool RemoveBrand { get; set; }

        [MinLength(1, ErrorMessage = "حداقل یک دسته‌بندی باید انتخاب شود.")]
        [MaxLength(10, ErrorMessage = "هر محصول حداکثر می‌تواند در ۱۰ دسته‌بندی باشد.")]
        public List<int>? CategoryIds { get; set; }

        public bool? IsActive { get; set; }

        [Range(0, 1000, ErrorMessage = "تعداد دفعات دانلود باید بین ۰ تا ۱۰۰۰ باشد.")]
        public int? DownloadLimit { get; set; }

        [Range(0, 3650, ErrorMessage = "مدت اعتبار دانلود باید بین ۰ تا ۳۶۵۰ روز باشد.")]
        public int? DownloadExpiryDays { get; set; }

        [Required(ErrorMessage = "نسخه‌ی رکورد (rowVersion) الزامی است.")]
        public byte[] RowVersion { get; set; } = null!;
    }
}
