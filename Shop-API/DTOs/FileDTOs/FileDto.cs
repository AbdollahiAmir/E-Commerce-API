namespace Shop_API.DTOs.FileDTOs
{
    public class FileDto
    {
        public Guid Id { get; set; }

        public byte[] RowVersion { get; set; } = null!;

        public string Title { get; set; } = null!;

        public string OriginalFileName { get; set; } = null!;

        public string Extension { get; set; } = null!;

        public string ContentType { get; set; } = null!;

        public long Size { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }

        public List<FileUsageDto> Usages { get; set; } = [];
    }

    public class FileUsageDto
    {
        public int ProductFileId { get; set; }

        public int ProductId { get; set; }

        public string ProductName { get; set; } = null!;
    }
}
