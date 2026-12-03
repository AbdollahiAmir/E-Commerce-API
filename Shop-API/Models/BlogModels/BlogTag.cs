namespace Shop_API.Models.BlogModels
{
    public class BlogTag
    {
        public int Id { get; set; }

        public string Name { get; set; } = null!;

        public string Slug { get; set; } = null!;

        public ICollection<BlogPostTag> Posts { get; set; } = new List<BlogPostTag>();
    }
}
