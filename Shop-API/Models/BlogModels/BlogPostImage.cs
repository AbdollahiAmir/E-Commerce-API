using Shop_API.Models.MediaModels;

namespace Shop_API.Models.BlogModels
{
    public class BlogPostImage
    {
        public int BlogPostId { get; set; }

        public BlogPost BlogPost { get; set; } = null!;

        public Guid MediaId { get; set; }

        public Media Media { get; set; } = null!;
    }
}
