using System.ComponentModel.DataAnnotations;
using Shop_API.Models.OrderModels;

namespace Shop_API.DTOs.OrderDTOs
{
    public class CheckoutPreviewDto
    {
        public decimal ItemsTotal { get; set; }

        public decimal ShippingCost { get; set; }

        public decimal Total { get; set; }

        public string? DiscountCode { get; set; }

        public decimal DiscountAmount { get; set; }
    }
}
