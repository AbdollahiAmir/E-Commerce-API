namespace Shop_API.Models.BlogModels
{
    public class BlogPostSlug
    {
        public int Id { get; set; }

        public int BlogPostId { get; set; }

        public BlogPost BlogPost { get; set; } = null!;

        public string Slug { get; set; } = null!;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
