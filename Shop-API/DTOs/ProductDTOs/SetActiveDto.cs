using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.ProductDTOs
{
    public class SetActiveDto
    {
        [Required(ErrorMessage = "وضعیت فعال بودن الزامی است.")]
        public bool? IsActive { get; set; }

        [Required(ErrorMessage = "نسخه‌ی رکورد (rowVersion) الزامی است.")]
        public byte[] RowVersion { get; set; } = null!;
    }
}
