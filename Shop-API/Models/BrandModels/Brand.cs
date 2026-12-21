using Shop_API.Models.AttributeModels;
using Shop_API.Models.MediaModels;
using Shop_API.Models.ProductModels;

namespace Shop_API.Models.BrandModels
{
    public class Brand
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Slug { get; set; } = string.Empty;

        public string? Description { get; set; }

        public Guid? LogoMediaId { get; set; }

        public Media? LogoMedia { get; set; }

        public string? LogoAlt { get; set; }

        public bool IsActive { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public string? MetaTitle { get; set; }

        public string? MetaDescription { get; set; }

        public string? CanonicalUrl { get; set; }

        public bool NoIndex { get; set; }

        public byte[] RowVersion { get; set; } = null!;

        public ICollection<Product> Products { get; set; } = new List<Product>();
    }
}