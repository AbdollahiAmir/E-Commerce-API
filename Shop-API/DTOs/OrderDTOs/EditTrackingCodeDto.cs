using System.ComponentModel.DataAnnotations;
using Shop_API.Models.OrderModels;

namespace Shop_API.DTOs.OrderDTOs
{
    public class EditTrackingCodeDto
    {
        [Required(ErrorMessage = "کد رهگیری الزامی است.")]
        [StringLength(100, ErrorMessage = "کد رهگیری نباید بیشتر از ۱۰۰ کاراکتر باشد.")]
        public string TrackingCode { get; set; } = null!;

        [Required(ErrorMessage = "نسخه‌ی رکورد (rowVersion) الزامی است.")]
        public byte[] RowVersion { get; set; } = null!;
    }
}
