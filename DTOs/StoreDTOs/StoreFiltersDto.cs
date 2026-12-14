namespace Shop_API.DTOs.StoreDTOs
{
    public class StoreFiltersDto
    {
        public decimal? MinPrice { get; set; }

        public decimal? MaxPrice { get; set; }

        public List<StoreFilterBrandDto> Brands { get; set; } = [];

        public List<StoreFilterAttributeDto> Attributes { get; set; } = [];
    }

    public class StoreFilterBrandDto
    {
        public string Name { get; set; } = null!;

        public string Slug { get; set; } = null!;

        public int Count { get; set; }
    }

    public class StoreFilterAttributeDto
    {
        public string Code { get; set; } = null!;

        public string Name { get; set; } = null!;

        public bool IsColor { get; set; }

        public List<StoreFilterValueDto> Values { get; set; } = [];
    }

    public class StoreFilterValueDto
    {
        public string Value { get; set; } = null!;

        public string? ColorCode { get; set; }

        public int Count { get; set; }
    }
}
