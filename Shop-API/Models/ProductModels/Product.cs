using Shop_API.Models.AttributeModels;
using Shop_API.Models.BrandModels;
using Shop_API.Models.CategoryModels;
using Shop_API.Models.DownloadModels;
using Shop_API.Models.VariantModels;

namespace Shop_API.Models.ProductModels
{
    public class Product
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Slug { get; set; } = string.Empty;

        public string? Description { get; set; }

        public bool IsActive { get; set; } = false;

        public ProductType Type { get; set; }

        public int? DownloadLimit { get; set; }

        public int? DownloadExpiryDays { get; set; }

        public int? BrandId { get; set; }

        public Brand? Brand { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public string? MetaTitle { get; set; }

        public string? MetaDescription { get; set; }

        public string? CanonicalUrl { get; set; }

        public bool NoIndex { get; set; }

        public byte[] RowVersion { get; set; } = null!;

        public ICollection<Category> Categories { get; set; } = new List<Category>();

        public ICollection<ProductVariant> Variants { get; set; } = new List<ProductVariant>();

        public ICollection<ProductImage> Images { get; set; } = new List<ProductImage>();

        public ICollection<ProductFile> Files { get; set; } = new List<ProductFile>();
    }
}