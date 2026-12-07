using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.ShippingDTOs
{
    public class CreateAddressDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "شهر معتبر نیست.")]
        public int CityId { get; set; }

        [Required(ErrorMessage = "نام گیرنده الزامی است.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "نام گیرنده باید بین ۲ تا ۱۰۰ کاراکتر باشد.")]
        public string ReceiverName { get; set; } = null!;

        [Required(ErrorMessage = "شماره موبایل گیرنده الزامی است.")]
        [StringLength(20, ErrorMessage = "شماره موبایل معتبر نیست.")]
        public string ReceiverPhone { get; set; } = null!;

        [Required(ErrorMessage = "کد پستی الزامی است.")]
        [RegularExpression(@"^[0-9]{10}\z", ErrorMessage = "کد پستی باید ۱۰ رقم انگلیسی باشد.")]
        public string PostalCode { get; set; } = null!;

        [Required(ErrorMessage = "نشانی الزامی است.")]
        [StringLength(500, MinimumLength = 5, ErrorMessage = "نشانی باید بین ۵ تا ۵۰۰ کاراکتر باشد.")]
        public string Line { get; set; } = null!;
    }
}
