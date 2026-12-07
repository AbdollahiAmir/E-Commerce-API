using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.CartDTOs
{
    public class MergeCartDto
    {
        [Required(ErrorMessage = "فهرست اقلام الزامی است.")]
        [MaxLength(50, ErrorMessage = "سبد خرید حداکثر ۵۰ قلم دارد.")]
        public List<MergeCartItemDto> Items { get; set; } = null!;
    }
}
