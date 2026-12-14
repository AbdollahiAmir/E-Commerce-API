namespace Shop_API.Models.PageModels
{
    public class Page
    {
        public int Id { get; set; }

        public string Slug { get; set; } = null!;

        public string Title { get; set; } = null!;

        public bool IsSystem { get; set; }

        public PageStatus Status { get; set; } = PageStatus.Draft;

        public DateTime? PublishedAt { get; set; }

        public string? SeoTitle { get; set; }

        public string? SeoDescription { get; set; }

        public Guid? OgImageMediaId { get; set; }

        public string ContentJson { get; set; } = null!;

        public bool ShowInHeader { get; set; }

        public bool ShowInFooter { get; set; }

        public int MenuOrder { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public int? CreatedByUserId { get; set; }

        public int? UpdatedByUserId { get; set; }

        public byte[] RowVersion { get; set; } = null!;

        public ICollection<PageImage> Images { get; set; } = new List<PageImage>();
    }
}
