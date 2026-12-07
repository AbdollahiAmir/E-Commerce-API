using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.ReturnDTOs
{
    public class CreateReturnItemDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "قلم سفارش معتبر نیست.")]
        public int OrderItemId { get; set; }

        [Range(1, 100, ErrorMessage = "تعداد باید بین ۱ تا ۱۰۰ باشد.")]
        public int Quantity { get; set; }
    }
}
