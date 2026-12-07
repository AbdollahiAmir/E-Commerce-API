using System.ComponentModel.DataAnnotations;
using Shop_API.Models.BlogModels;

namespace Shop_API.DTOs.BlogDTOs
{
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
