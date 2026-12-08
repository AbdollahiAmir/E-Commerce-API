namespace Shop_API.Models.ProductModels
{
    public class ProductFile
    {
        public int Id { get; set; }

        public int ProductId { get; set; }

        public Product Product { get; set; } = null!;

        public string Title { get; set; } = null!;

        public string? StorageKey { get; set; }

        public string? ExternalUrl { get; set; }

        public string? FileName { get; set; }

        public long? Size { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
