using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.BlogDTOs
{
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
}
