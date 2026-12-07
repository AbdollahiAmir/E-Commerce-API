using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.BlogDTOs
{
    public class PublicBlogTagDto
    {
        public string Name { get; set; } = null!;

        public string Slug { get; set; } = null!;

        public int PostCount { get; set; }
    }
}
