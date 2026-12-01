using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.ShippingDTOs
{
    public class ProvinceDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = null!;

        public bool IsActive { get; set; }

        public byte[] RowVersion { get; set; } = null!;
    }

    public class CreateProvinceDto
    {
        [Required(ErrorMessage = "نام استان الزامی است.")]
        [StringLength(100, ErrorMessage = "نام استان نباید بیشتر از ۱۰۰ کاراکتر باشد.")]
        public string Name { get; set; } = null!;

        public bool IsActive { get; set; }
    }

    public class EditProvinceDto
    {
        [StringLength(100, ErrorMessage = "نام استان نباید بیشتر از ۱۰۰ کاراکتر باشد.")]
        public string? Name { get; set; }

        public bool? IsActive { get; set; }

        [Required(ErrorMessage = "نسخه‌ی رکورد (rowVersion) الزامی است.")]
        public byte[] RowVersion { get; set; } = null!;
    }

    public class CityDto
    {
        public int Id { get; set; }

        public int ProvinceId { get; set; }

        public string ProvinceName { get; set; } = null!;

        public string Name { get; set; } = null!;

        public decimal ShippingCost { get; set; }

        public bool IsActive { get; set; }

        public byte[] RowVersion { get; set; } = null!;
    }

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

    public class AddressDto
    {
        public int Id { get; set; }

        public int ProvinceId { get; set; }

        public string ProvinceName { get; set; } = null!;

        public int CityId { get; set; }

        public string CityName { get; set; } = null!;

        public decimal ShippingCost { get; set; }

        public bool IsDeliverable { get; set; }

        public string ReceiverName { get; set; } = null!;

        public string ReceiverPhone { get; set; } = null!;

        public string PostalCode { get; set; } = null!;

        public string Line { get; set; } = null!;

        public byte[] RowVersion { get; set; } = null!;
    }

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

    public class EditAddressDto : CreateAddressDto
    {
        [Required(ErrorMessage = "نسخه‌ی رکورد (rowVersion) الزامی است.")]
        public byte[] RowVersion { get; set; } = null!;
    }
}
