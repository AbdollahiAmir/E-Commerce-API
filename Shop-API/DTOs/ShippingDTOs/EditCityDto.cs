using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.ShippingDTOs
{
    public class EditCityDto
    {
        [StringLength(100, ErrorMessage = "نام شهر نباید بیشتر از ۱۰۰ کاراکتر باشد.")]
        public string? Name { get; set; }

        [Range(0d, 1000000000000d, ErrorMessage = "هزینه‌ی ارسال معتبر نیست.")]
        public decimal? ShippingCost { get; set; }

        public bool? IsActive { get; set; }

        [Required(ErrorMessage = "نسخه‌ی رکورد (rowVersion) الزامی است.")]
        public byte[] RowVersion { get; set; } = null!;
    }
}
