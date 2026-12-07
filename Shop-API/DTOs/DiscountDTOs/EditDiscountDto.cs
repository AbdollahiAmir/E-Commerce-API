using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.DiscountDTOs
{
    public class EditDiscountDto : SaveDiscountDto
    {
        [Required(ErrorMessage = "نسخه‌ی رکورد (rowVersion) الزامی است.")]
        public byte[] RowVersion { get; set; } = null!;
    }
}
