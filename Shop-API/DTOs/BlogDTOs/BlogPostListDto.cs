using System.ComponentModel.DataAnnotations;
using Shop_API.Models.BlogModels;

namespace Shop_API.DTOs.BlogDTOs
{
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
}
