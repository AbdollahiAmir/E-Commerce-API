namespace Shop_API.Models.BlogModels
{
    public class BlogCategory
    {
        public int Id { get; set; }

        public string Name { get; set; } = null!;

        public string Slug { get; set; } = null!;

        public string? Description { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public byte[] RowVersion { get; set; } = null!;

        public ICollection<BlogPost> Posts { get; set; } = new List<BlogPost>();
    }
}
