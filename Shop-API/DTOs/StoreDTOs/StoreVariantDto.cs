namespace Shop_API.DTOs.StoreDTOs
{
    public class StoreVariantDto
    {
        public int Id { get; set; }

        public string Sku { get; set; } = null!;

        public decimal Price { get; set; }

        public bool InStock { get; set; }

        public int MaxQuantity { get; set; }

        public bool IsPurchasable { get; set; }

        public string? Description { get; set; }

        public bool UseProductImages { get; set; }

        public List<StoreAttributeValueDto> Attributes { get; set; } = [];

        public List<StoreImageDto> Images { get; set; } = [];
    }

    public class StoreAttributeValueDto
    {
        public string Name { get; set; } = null!;

        public string Code { get; set; } = null!;

        public bool IsColor { get; set; }

        public string Value { get; set; } = null!;

        public string? ColorCode { get; set; }
    }
}
