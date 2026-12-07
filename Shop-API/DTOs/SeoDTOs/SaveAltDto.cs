using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.SeoDTOs
{
    public class SaveAltDto
    {
        [StringLength(200, ErrorMessage = "متن جایگزین (alt) نمی‌تواند بیشتر از ۲۰۰ کاراکتر باشد.")]
        public string? AltText { get; set; }

        [Required(ErrorMessage = "نسخه‌ی رکورد (rowVersion) الزامی است.")]
        public byte[] RowVersion { get; set; } = null!;
    }
}
