using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.CartDTOs
{
    public class CartDto
    {
        public List<CartItemDto> Items { get; set; } = [];

        public decimal ItemsTotal { get; set; }

        public bool CanCheckout { get; set; }
    }
}
