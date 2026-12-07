using System.ComponentModel.DataAnnotations;
using Shop_API.Models.OrderModels;

namespace Shop_API.DTOs.ReturnDTOs
{
    public class ReturnItemDto
    {
        public int OrderItemId { get; set; }

        public string ProductName { get; set; } = null!;

        public string Sku { get; set; } = null!;

        public string? VariantTitle { get; set; }

        public decimal UnitPrice { get; set; }

        public decimal NetValue { get; set; }

        public int Quantity { get; set; }

        public bool Restocked { get; set; }
    }
}
