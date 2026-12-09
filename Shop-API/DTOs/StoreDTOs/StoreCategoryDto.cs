namespace Shop_API.DTOs.StoreDTOs
{
    public class StoreCategoryDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = null!;

        public string Slug { get; set; } = null!;

        public string? Description { get; set; }

        public Guid? ImageMediaId { get; set; }

        public string? ImageAlt { get; set; }

        public int? ParentId { get; set; }

        public int ProductCount { get; set; }

        public string? MetaTitle { get; set; }

        public string? MetaDescription { get; set; }

        public string? CanonicalUrl { get; set; }

        public bool NoIndex { get; set; }

        public List<StoreCategoryDto> Children { get; set; } = [];
    }
}
