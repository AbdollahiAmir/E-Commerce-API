using System.ComponentModel.DataAnnotations;
using Shop_API.Models.BlogModels;

namespace Shop_API.DTOs.BlogDTOs
{
    public class SaveBlogPostDto
    {
        [Required(ErrorMessage = "عنوان مطلب الزامی است.")]
        [StringLength(200, ErrorMessage = "عنوان نباید بیشتر از ۲۰۰ کاراکتر باشد.")]
        public string Title { get; set; } = null!;

        [StringLength(200, ErrorMessage = "نشانی (Slug) نباید بیشتر از ۲۰۰ کاراکتر باشد.")]
        public string? Slug { get; set; }

        [StringLength(500, ErrorMessage = "خلاصه نباید بیشتر از ۵۰۰ کاراکتر باشد.")]
        public string? Summary { get; set; }

        [Required(ErrorMessage = "متن مطلب الزامی است.")]
        [StringLength(200000, ErrorMessage = "متن مطلب بیش از حد مجاز طولانی است.")]
        public string Content { get; set; } = null!;

        public Guid? CoverMediaId { get; set; }

        [StringLength(200, ErrorMessage = "متن جایگزین تصویر شاخص نباید بیشتر از ۲۰۰ کاراکتر باشد.")]
        public string? CoverAlt { get; set; }

        public int? CategoryId { get; set; }

        [MaxLength(10, ErrorMessage = "حداکثر ۱۰ تگ مجاز است.")]
        public List<string>? TagNames { get; set; }

        [StringLength(200, ErrorMessage = "عنوان سئو نباید بیشتر از ۲۰۰ کاراکتر باشد.")]
        public string? MetaTitle { get; set; }

        [StringLength(320, ErrorMessage = "توضیح سئو نباید بیشتر از ۳۲۰ کاراکتر باشد.")]
        public string? MetaDescription { get; set; }
    }
}
