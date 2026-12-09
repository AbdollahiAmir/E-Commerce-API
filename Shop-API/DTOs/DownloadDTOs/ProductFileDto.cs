namespace Shop_API.DTOs.DownloadDTOs
{
    public class ProductFileDto
    {
        public int Id { get; set; }

        public string Title { get; set; } = null!;

        public Guid? FileId { get; set; }

        public string? FileName { get; set; }

        public long? Size { get; set; }

        public string? ExternalUrl { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
