using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.BlogDTOs
{
    public class BlogTagDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = null!;

        public string Slug { get; set; } = null!;

        public int PostCount { get; set; }
    }
}
