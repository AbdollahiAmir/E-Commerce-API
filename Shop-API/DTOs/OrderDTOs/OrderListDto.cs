using System.ComponentModel.DataAnnotations;
using Shop_API.Models.OrderModels;

namespace Shop_API.DTOs.OrderDTOs
{
    public class OrderListDto
    {
        public int Id { get; set; }

        public int UserId { get; set; }

        public OrderStatus Status { get; set; }

        public decimal Total { get; set; }

        public string ReceiverName { get; set; } = null!;

        public int ItemCount { get; set; }

        public bool RefundRequired { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
