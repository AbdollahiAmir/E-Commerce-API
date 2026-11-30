namespace Shop_API.DTOs.ProductDTOs
{
    public class ProductImageDto
    {
        public int Id { get; set; }

        public int ProductId { get; set; }

        public Guid MediaId { get; set; }

        public string? AltText { get; set; }

        public int DisplayOrder { get; set; }

        public bool IsMain { get; set; }

        public DateTime CreatedAt { get; set; }

        public byte[] RowVersion { get; set; } = null!;
    }
}
