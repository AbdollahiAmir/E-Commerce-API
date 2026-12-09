using Shop_API.Models.ProductModels;

namespace Shop_API.DTOs.StoreDTOs
{
    public class StoreProductListDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = null!;

        public string Slug { get; set; } = null!;

        public ProductType Type { get; set; }

        public string? BrandName { get; set; }

        public string? BrandSlug { get; set; }

        public decimal MinPrice { get; set; }

        public decimal MaxPrice { get; set; }

        public bool InStock { get; set; }

        public Guid? ImageMediaId { get; set; }

        public string? ImageAlt { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
