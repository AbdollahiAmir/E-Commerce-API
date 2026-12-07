using System.ComponentModel.DataAnnotations;
using Shop_API.Models.BlogModels;

namespace Shop_API.DTOs.BlogDTOs
{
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
}
