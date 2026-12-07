using System.ComponentModel.DataAnnotations;
using Shop_API.Models.OrderModels;

namespace Shop_API.DTOs.OrderDTOs
{
    public class OrderItemDto
    {
        public int Id { get; set; }

        public int? VariantId { get; set; }

        public int ProductId { get; set; }

        public string ProductName { get; set; } = null!;

        public string Sku { get; set; } = null!;

        public string? VariantTitle { get; set; }

        public decimal UnitPrice { get; set; }

        public decimal DiscountAmount { get; set; }

        public int Quantity { get; set; }
    }
}
