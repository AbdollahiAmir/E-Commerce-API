using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.ShippingDTOs
{
    public class EditAddressDto : CreateAddressDto
    {
        [Required(ErrorMessage = "نسخه‌ی رکورد (rowVersion) الزامی است.")]
        public byte[] RowVersion { get; set; } = null!;
    }
}
