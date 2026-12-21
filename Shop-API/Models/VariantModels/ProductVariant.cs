using Shop_API.Models.AttributeModels;
using Shop_API.Models.ProductModels;

namespace Shop_API.Models.VariantModels
{
    public class ProductVariant
    {
        public int Id { get; set; }

        public int ProductId { get; set; }

        public Product Product { get; set; } = null!;

        public string SKU { get; set; } = string.Empty;

        public string? Description { get; set; }

        public bool UseProductDescription { get; set; }

        public bool UseProductImages { get; set; }

        public decimal Price { get; set; }

        public decimal? CostPrice { get; set; }

        public int StockQuantity { get; set; }

        public bool IsActive { get; set; } = false;

        public byte[] CombinationKey { get; set; } = null!;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public byte[] RowVersion { get; set; } = null!;

        public ICollection<VariantAttribute> AttributeValues { get; set; } = new List<VariantAttribute>();

        public ICollection<ProductVariantImage> Images { get; set; } = new List<ProductVariantImage>();
    }
}