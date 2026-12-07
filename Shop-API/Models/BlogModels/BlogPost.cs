using Shop_API.Models.MediaModels;

namespace Shop_API.Models.BlogModels
{
    public class BlogPost
    {
        public int Id { get; set; }

        public string Title { get; set; } = null!;

        public string Slug { get; set; } = null!;

        public string? Summary { get; set; }

        public string Content { get; set; } = null!;

        public BlogPostStatus Status { get; set; } = BlogPostStatus.Draft;

        public string PlainText { get; set; } = string.Empty;

        public string? CoverAlt { get; set; }

        public DateTime? DeletedAt { get; set; }

        public string? MetaTitle { get; set; }

        public string? MetaDescription { get; set; }

        public string? CanonicalUrl { get; set; }

        public bool NoIndex { get; set; }

        public long ViewCount { get; set; }

        public int? CategoryId { get; set; }

        public BlogCategory? Category { get; set; }

        public Guid? CoverMediaId { get; set; }

        public Media? CoverMedia { get; set; }

        public int? AuthorUserId { get; set; }

        public DateTime? PublishedAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public byte[] RowVersion { get; set; } = null!;

        public ICollection<BlogPostImage> Images { get; set; } = new List<BlogPostImage>();

        public ICollection<BlogPostSlug> OldSlugs { get; set; } = new List<BlogPostSlug>();

        public ICollection<BlogPostTag> Tags { get; set; } = new List<BlogPostTag>();

        public ICollection<BlogPostProduct> ProductLinks { get; set; } = new List<BlogPostProduct>();

        public ICollection<BlogComment> Comments { get; set; } = new List<BlogComment>();
    }
}
