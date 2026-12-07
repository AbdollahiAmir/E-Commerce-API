using System.ComponentModel.DataAnnotations;
using Shop_API.Models.BlogModels;

namespace Shop_API.DTOs.BlogDTOs
{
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
}
