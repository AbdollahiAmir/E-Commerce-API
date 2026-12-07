using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.BlogDTOs
{
    public class SaveBlogCategoryDto
    {
        [Required(ErrorMessage = "نام دسته‌بندی الزامی است.")]
        [StringLength(100, ErrorMessage = "نام دسته‌بندی نباید بیشتر از ۱۰۰ کاراکتر باشد.")]
        public string Name { get; set; } = null!;

        [StringLength(100, ErrorMessage = "نشانی (Slug) نباید بیشتر از ۱۰۰ کاراکتر باشد.")]
        public string? Slug { get; set; }

        [StringLength(500, ErrorMessage = "توضیح نباید بیشتر از ۵۰۰ کاراکتر باشد.")]
        public string? Description { get; set; }
    }
}
