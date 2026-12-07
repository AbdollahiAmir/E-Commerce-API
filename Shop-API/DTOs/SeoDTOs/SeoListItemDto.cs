namespace Shop_API.DTOs.SeoDTOs
{
    public class SeoListItemDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = null!;

        public string Slug { get; set; } = null!;

        public string? MetaTitle { get; set; }

        public string? MetaDescription { get; set; }

        public string? CanonicalUrl { get; set; }

        public bool NoIndex { get; set; }

        public bool IsComplete { get; set; }
    }
}
