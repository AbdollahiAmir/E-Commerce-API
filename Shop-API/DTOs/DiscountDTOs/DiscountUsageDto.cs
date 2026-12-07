using System.ComponentModel.DataAnnotations;
using Shop_API.Models.DiscountModels;
using Shop_API.Models.OrderModels;

namespace Shop_API.DTOs.DiscountDTOs
{
    public class DiscountUsageDto
    {
        public int OrderId { get; set; }

        public int UserId { get; set; }

        public OrderStatus Status { get; set; }

        public decimal DiscountAmount { get; set; }

        public decimal Total { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
