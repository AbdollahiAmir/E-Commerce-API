using System.ComponentModel.DataAnnotations;
using Shop_API.Models.OrderModels;

namespace Shop_API.DTOs.OrderDTOs
{
    public class OrderStatusHistoryDto
    {
        public OrderStatus? FromStatus { get; set; }

        public OrderStatus ToStatus { get; set; }

        public int? ChangedByUserId { get; set; }

        public string? ChangedByName { get; set; }

        public string? Note { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
