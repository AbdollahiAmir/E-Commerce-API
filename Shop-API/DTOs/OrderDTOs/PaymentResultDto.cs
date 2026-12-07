using System.ComponentModel.DataAnnotations;
using Shop_API.Models.OrderModels;

namespace Shop_API.DTOs.OrderDTOs
{
    public class PaymentResultDto
    {
        public int OrderId { get; set; }

        public string Result { get; set; } = null!;

        public long? RefId { get; set; }
    }
}
