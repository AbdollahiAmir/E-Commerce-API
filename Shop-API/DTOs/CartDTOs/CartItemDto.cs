using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.CartDTOs
{
    public class CartItemDto
    {
        public int VariantId { get; set; }

        public int ProductId { get; set; }

        public string ProductName { get; set; } = null!;

        public string Sku { get; set; } = null!;

        public string? VariantTitle { get; set; }

        public Guid? ImageMediaId { get; set; }

        public decimal UnitPrice { get; set; }

        public int Quantity { get; set; }

        public decimal LineTotal { get; set; }

        public int AvailableQuantity { get; set; }

        public bool IsAvailable { get; set; }
    }
}
