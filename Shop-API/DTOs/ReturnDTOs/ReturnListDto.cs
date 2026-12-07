using System.ComponentModel.DataAnnotations;
using Shop_API.Models.OrderModels;

namespace Shop_API.DTOs.ReturnDTOs
{
    public class ReturnListDto
    {
        public int Id { get; set; }

        public int OrderId { get; set; }

        public int UserId { get; set; }

        public ReturnStatus Status { get; set; }

        public int ItemCount { get; set; }

        public decimal? RefundAmount { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
