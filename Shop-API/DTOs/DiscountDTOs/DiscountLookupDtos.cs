namespace Shop_API.DTOs.DiscountDTOs
{
    public class DiscountCategoryDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = null!;

        public int? ParentId { get; set; }

        public string Path { get; set; } = null!;
    }

    public class DiscountBrandDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = null!;
    }
}
