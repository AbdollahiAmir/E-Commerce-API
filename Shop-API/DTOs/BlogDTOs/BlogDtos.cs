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

    public class EditBlogPostDto : SaveBlogPostDto
    {
        [Required(ErrorMessage = "نسخه‌ی رکورد (rowVersion) الزامی است.")]
        public byte[] RowVersion { get; set; } = null!;
    }

    public class PublishBlogPostDto
    {
        public DateTimeOffset? PublishAt { get; set; }
    }

    public class BlogPostListDto
    {
        public int Id { get; set; }

        public string Title { get; set; } = null!;

        public string Slug { get; set; } = null!;

        public string? Summary { get; set; }

        public BlogPostStatus Status { get; set; }

        public bool IsScheduled { get; set; }

        public Guid? CoverMediaId { get; set; }

        public int? CategoryId { get; set; }

        public string? CategoryName { get; set; }

        public int? AuthorUserId { get; set; }

        public string? AuthorName { get; set; }

        public long ViewCount { get; set; }

        public DateTime? PublishedAt { get; set; }

        public DateTime? DeletedAt { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }
    }

    public class BlogPostDto : BlogPostListDto
    {
        public string Content { get; set; } = null!;

        public string? CoverAlt { get; set; }

        public string? MetaTitle { get; set; }

        public string? MetaDescription { get; set; }

        public List<string> TagNames { get; set; } = [];

        public List<int> ProductIds { get; set; } = [];

        public List<Guid> ImageMediaIds { get; set; } = [];

        public byte[] RowVersion { get; set; } = null!;
    }

    public class PublicBlogPostListDto
    {
        public string Title { get; set; } = null!;

        public string Slug { get; set; } = null!;

        public string? Summary { get; set; }

        public Guid? CoverMediaId { get; set; }

        public string? CoverAlt { get; set; }

        public string? CategoryName { get; set; }

        public string? CategorySlug { get; set; }

        public List<PublicBlogTagDto> Tags { get; set; } = [];

        public string? AuthorName { get; set; }

        public long ViewCount { get; set; }

        public DateTime PublishedAt { get; set; }
    }

    public class PublicBlogLinkDto
    {
        public string Title { get; set; } = null!;

        public string Slug { get; set; } = null!;

        public Guid? CoverMediaId { get; set; }

        public string? CoverAlt { get; set; }
    }

    public class BlogProductCardDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = null!;

        public string Slug { get; set; } = null!;

        public decimal MinPrice { get; set; }

        public bool InStock { get; set; }

        public Guid? ImageMediaId { get; set; }

        public string? ImageAlt { get; set; }
    }

    public class PublicBlogPostDto : PublicBlogPostListDto
    {
        public string Content { get; set; } = null!;

        public string? MetaTitle { get; set; }

        public string? MetaDescription { get; set; }

        public int CommentCount { get; set; }

        public PublicBlogLinkDto? Previous { get; set; }

        public PublicBlogLinkDto? Next { get; set; }

        public List<PublicBlogPostListDto> Related { get; set; } = [];

        public List<BlogProductCardDto> Products { get; set; } = [];

        public List<Guid> ImageMediaIds { get; set; } = [];
    }
}
