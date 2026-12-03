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

    public class EditBlogCategoryDto : SaveBlogCategoryDto
    {
        [Required(ErrorMessage = "نسخه‌ی رکورد (rowVersion) الزامی است.")]
        public byte[] RowVersion { get; set; } = null!;
    }

    public class BlogCategoryDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = null!;

        public string Slug { get; set; } = null!;

        public string? Description { get; set; }

        public int PostCount { get; set; }

        public DateTime CreatedAt { get; set; }

        public byte[] RowVersion { get; set; } = null!;
    }

    public class BlogTagDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = null!;

        public string Slug { get; set; } = null!;

        public int PostCount { get; set; }
    }

    public class PublicBlogCategoryDto
    {
        public string Name { get; set; } = null!;

        public string Slug { get; set; } = null!;

        public string? Description { get; set; }

        public int PostCount { get; set; }
    }

    public class PublicBlogTagDto
    {
        public string Name { get; set; } = null!;

        public string Slug { get; set; } = null!;

        public int PostCount { get; set; }
    }
}
