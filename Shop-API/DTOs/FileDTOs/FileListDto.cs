namespace Shop_API.DTOs.FileDTOs
{
    public class FileListDto
    {
        public Guid Id { get; set; }

        public string Title { get; set; } = null!;

        public string OriginalFileName { get; set; } = null!;

        public string Extension { get; set; } = null!;

        public long Size { get; set; }

        public DateTime CreatedAt { get; set; }

        public bool IsUsed { get; set; }

        public int UsageCount { get; set; }
    }
}
