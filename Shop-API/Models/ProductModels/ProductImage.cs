using Shop_API.Models.AttributeModels;
using Shop_API.Models.MediaModels;

namespace Shop_API.Models.ProductModels
{
    public class ProductImage
    {
        public int Id { get; set; }

        public int ProductId { get; set; }

        public Product Product { get; set; } = null!;

        public Guid MediaId { get; set; }

        public Media Media { get; set; } = null!;

        public string? AltText { get; set; }

        public int DisplayOrder { get; set; }

        public bool IsMain { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public byte[] RowVersion { get; set; } = null!;
    }
}
