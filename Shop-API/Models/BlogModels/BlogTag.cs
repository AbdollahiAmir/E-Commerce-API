namespace Shop_API.Models.BlogModels
{
    public class BlogTag
    {
        public int Id { get; set; }

        public string Name { get; set; } = null!;

        public string Slug { get; set; } = null!;

        public string? MetaTitle { get; set; }

        public string? MetaDescription { get; set; }

        public string? CanonicalUrl { get; set; }

        public bool NoIndex { get; set; }

        public ICollection<BlogPostTag> Posts { get; set; } = new List<BlogPostTag>();
    }
}
