using System.ComponentModel.DataAnnotations;
using Shop_API.Models.DiscountModels;
using Shop_API.Models.OrderModels;

namespace Shop_API.DTOs.DiscountDTOs
{
    public class DiscountProductDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = null!;
    }
}
