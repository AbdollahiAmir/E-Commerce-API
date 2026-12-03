namespace Shop_API.Models.BlogModels
{
    public class BlogPostProduct
    {
        public int BlogPostId { get; set; }

        public BlogPost BlogPost { get; set; } = null!;

        public int ProductId { get; set; }
    }
}
