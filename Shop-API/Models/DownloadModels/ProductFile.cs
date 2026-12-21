using Shop_API.Models.AttributeModels;
using Shop_API.Models.FileModels;
using Shop_API.Models.ProductModels;

namespace Shop_API.Models.DownloadModels
{
    public class ProductFile
    {
        public int Id { get; set; }

        public int ProductId { get; set; }

        public Product Product { get; set; } = null!;

        public string Title { get; set; } = null!;

        public Guid? FileAssetId { get; set; }

        public FileAsset? FileAsset { get; set; }

        public string? ExternalUrl { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
