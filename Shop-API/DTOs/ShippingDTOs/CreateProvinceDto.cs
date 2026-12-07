using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.ShippingDTOs
{
    public class CreateProvinceDto
    {
        [Required(ErrorMessage = "نام استان الزامی است.")]
        [StringLength(100, ErrorMessage = "نام استان نباید بیشتر از ۱۰۰ کاراکتر باشد.")]
        public string Name { get; set; } = null!;

        public bool IsActive { get; set; }
    }
}
