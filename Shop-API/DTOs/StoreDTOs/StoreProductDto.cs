using Shop_API.Models.BrandModels;
using Shop_API.Models.ProductModels;

namespace Shop_API.DTOs.StoreDTOs
{
    public class StoreProductDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = null!;

        public string Slug { get; set; } = null!;

        public string? Description { get; set; }

        public ProductType Type { get; set; }

        public StoreBrandRefDto? Brand { get; set; }

        public List<StoreCategoryRefDto> Categories { get; set; } = [];

        public decimal MinPrice { get; set; }

        public decimal MaxPrice { get; set; }

        public bool InStock { get; set; }

        public bool IsPurchasable { get; set; }

        public int? DownloadLimit { get; set; }

        public int? DownloadExpiryDays { get; set; }

        public List<StoreImageDto> Images { get; set; } = [];

        public List<StoreVariantDto> Variants { get; set; } = [];

        public string? MetaTitle { get; set; }

        public string? MetaDescription { get; set; }

        public string? CanonicalUrl { get; set; }

        public bool NoIndex { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }
    }

    public class StoreBrandRefDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = null!;

        public string Slug { get; set; } = null!;
    }

    public class StoreCategoryRefDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = null!;

        public string Slug { get; set; } = null!;
    }
}
