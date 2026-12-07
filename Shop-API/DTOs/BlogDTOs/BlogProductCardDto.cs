using System.ComponentModel.DataAnnotations;
using Shop_API.Models.BlogModels;

namespace Shop_API.DTOs.BlogDTOs
{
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
}
