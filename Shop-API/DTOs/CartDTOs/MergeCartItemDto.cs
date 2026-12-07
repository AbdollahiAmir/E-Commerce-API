using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.CartDTOs
{
    public class MergeCartItemDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "شناسه‌ی نوع محصول معتبر نیست.")]
        public int VariantId { get; set; }

        [Range(1, 100, ErrorMessage = "تعداد باید بین ۱ تا ۱۰۰ باشد.")]
        public int Quantity { get; set; }
    }
}
