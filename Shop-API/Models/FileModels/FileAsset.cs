using Shop_API.Models.DownloadModels;
using Shop_API.Models.ProductModels;

namespace Shop_API.Models.FileModels
{
    public class FileAsset
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public string Title { get; set; } = null!;

        public string OriginalFileName { get; set; } = null!;

        public string Extension { get; set; } = null!;

        public string StorageKey { get; set; } = null!;

        public string ContentType { get; set; } = null!;

        public long Size { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public bool IsUploading { get; set; }

        public DateTime? UploadStartedAt { get; set; }

        public bool IsDeleting { get; set; }

        public DateTime? DeletionRequestedAt { get; set; }

        public byte[] RowVersion { get; set; } = null!;

        public ICollection<ProductFile> ProductFiles { get; set; } = new List<ProductFile>();
    }
}
