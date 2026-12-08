namespace Shop_API.DTOs.DownloadDTOs
{
    public class PurchasedDownloadDto
    {
        public int OrderId { get; set; }

        public int OrderItemId { get; set; }

        public int ProductId { get; set; }

        public string ProductName { get; set; } = null!;

        public DateTime? ExpiresAt { get; set; }

        public bool IsExpired { get; set; }

        public List<PurchasedFileDto> Files { get; set; } = [];
    }

    public class PurchasedFileDto
    {
        public int FileId { get; set; }

        public string Title { get; set; } = null!;

        public long? Size { get; set; }

        public int? RemainingDownloads { get; set; }
    }
}
