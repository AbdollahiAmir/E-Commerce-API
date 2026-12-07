using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.CartDTOs
{
    public class SetCartItemDto
    {
        [Range(1, 100, ErrorMessage = "تعداد باید بین ۱ تا ۱۰۰ باشد.")]
        public int Quantity { get; set; }
    }
}
