namespace Shop_API.DTOs.BlogDTOs
{
    public class PublicBlogPostDto : PublicBlogPostListDto
    {
        public string Content { get; set; } = null!;

        public string? MetaTitle { get; set; }

        public string? MetaDescription { get; set; }

        public string? CanonicalUrl { get; set; }

        public bool NoIndex { get; set; }

        public int CommentCount { get; set; }

        public PublicBlogLinkDto? Previous { get; set; }

        public PublicBlogLinkDto? Next { get; set; }

        public List<PublicBlogPostListDto> Related { get; set; } = [];

        public List<BlogProductCardDto> Products { get; set; } = [];

        public List<Guid> ImageMediaIds { get; set; } = [];
    }
}
