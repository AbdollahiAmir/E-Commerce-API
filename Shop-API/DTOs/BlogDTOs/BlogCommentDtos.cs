using System.ComponentModel.DataAnnotations;
using Shop_API.Models.BlogModels;

namespace Shop_API.DTOs.BlogDTOs
{
    public class SaveBlogCommentDto
    {
        [Required(ErrorMessage = "متن نظر الزامی است.")]
        [StringLength(2000, MinimumLength = 2, ErrorMessage = "متن نظر باید بین ۲ تا ۲۰۰۰ کاراکتر باشد.")]
        public string Body { get; set; } = null!;

        public int? ParentId { get; set; }
    }

    public class BlogCommentCreatedDto
    {
        public int Id { get; set; }

        public BlogCommentStatus Status { get; set; }
    }

    public class PublicBlogCommentDto
    {
        public int Id { get; set; }

        public int? ParentId { get; set; }

        public string AuthorName { get; set; } = null!;

        public string Body { get; set; } = null!;

        public DateTime CreatedAt { get; set; }

        public List<PublicBlogCommentDto> Replies { get; set; } = [];
    }

    public class BlogCommentAdminDto
    {
        public int Id { get; set; }

        public int BlogPostId { get; set; }

        public string PostTitle { get; set; } = null!;

        public string PostSlug { get; set; } = null!;

        public int? ParentId { get; set; }

        public int? UserId { get; set; }

        public string? AuthorName { get; set; }

        public string Body { get; set; } = null!;

        public BlogCommentStatus Status { get; set; }

        public DateTime CreatedAt { get; set; }

        public int? ModeratedByUserId { get; set; }

        public string? ModeratedByName { get; set; }

        public DateTime? ModeratedAt { get; set; }
    }
}
