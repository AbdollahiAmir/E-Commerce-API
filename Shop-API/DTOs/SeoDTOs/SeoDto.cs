namespace Shop_API.DTOs.SeoDTOs
{
    public class SeoDto
    {
        public int Id { get; set; }

        public SeoTarget Target { get; set; }

        public string Name { get; set; } = null!;

        public string Slug { get; set; } = null!;

        public string? MetaTitle { get; set; }

        public string? MetaDescription { get; set; }

        public string? CanonicalUrl { get; set; }

        public bool NoIndex { get; set; }

        public string? CoverAlt { get; set; }

        public byte[]? RowVersion { get; set; }
    }
}
