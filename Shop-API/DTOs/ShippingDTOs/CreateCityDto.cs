using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.ShippingDTOs
{
    public class CreateCityDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "استان معتبر نیست.")]
        public int ProvinceId { get; set; }

        [Required(ErrorMessage = "نام شهر الزامی است.")]
        [StringLength(100, ErrorMessage = "نام شهر نباید بیشتر از ۱۰۰ کاراکتر باشد.")]
        public string Name { get; set; } = null!;

        [Required(ErrorMessage = "هزینه‌ی ارسال الزامی است.")]
        [Range(0d, 1000000000000d, ErrorMessage = "هزینه‌ی ارسال معتبر نیست.")]
        public decimal? ShippingCost { get; set; }

        public bool IsActive { get; set; }
    }
}
