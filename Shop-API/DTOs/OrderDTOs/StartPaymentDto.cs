using System.ComponentModel.DataAnnotations;
using Shop_API.Models.OrderModels;

namespace Shop_API.DTOs.OrderDTOs
{
    public class StartPaymentDto
    {
        public string? PaymentUrl { get; set; }
    }
}
