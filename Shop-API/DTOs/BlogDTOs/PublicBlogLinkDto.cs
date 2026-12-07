using System.ComponentModel.DataAnnotations;
using Shop_API.Models.BlogModels;

namespace Shop_API.DTOs.BlogDTOs
{
    public class PublicBlogLinkDto
    {
        public string Title { get; set; } = null!;

        public string Slug { get; set; } = null!;

        public Guid? CoverMediaId { get; set; }

        public string? CoverAlt { get; set; }
    }
}
