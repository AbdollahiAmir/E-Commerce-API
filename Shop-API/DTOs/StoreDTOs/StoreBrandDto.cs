namespace Shop_API.DTOs.StoreDTOs
{
    public class StoreBrandDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = null!;

        public string Slug { get; set; } = null!;

        public string? Description { get; set; }

        public Guid? LogoMediaId { get; set; }

        public string? LogoAlt { get; set; }

        public int ProductCount { get; set; }

        public string? MetaTitle { get; set; }

        public string? MetaDescription { get; set; }

        public string? CanonicalUrl { get; set; }

        public bool NoIndex { get; set; }
    }
}
