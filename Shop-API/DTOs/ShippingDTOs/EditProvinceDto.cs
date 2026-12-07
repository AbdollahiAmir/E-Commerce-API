using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.ShippingDTOs
{
    public class EditProvinceDto
    {
        [StringLength(100, ErrorMessage = "نام استان نباید بیشتر از ۱۰۰ کاراکتر باشد.")]
        public string? Name { get; set; }

        public bool? IsActive { get; set; }

        [Required(ErrorMessage = "نسخه‌ی رکورد (rowVersion) الزامی است.")]
        public byte[] RowVersion { get; set; } = null!;
    }
}
