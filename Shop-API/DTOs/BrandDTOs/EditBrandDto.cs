using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.BrandDTOs
{
    public class EditBrandDto
    {
        [StringLength(150, ErrorMessage = "نام برند نباید بیشتر از ۱۵۰ کاراکتر باشد.")]
        public string? Name { get; set; }

        [StringLength(200, ErrorMessage = "نشانی (Slug) نباید بیشتر از ۲۰۰ کاراکتر باشد.")]
        public string? Slug { get; set; }

        [StringLength(1000, ErrorMessage = "توضیحات نباید بیشتر از ۱۰۰۰ کاراکتر باشد.")]
        public string? Description { get; set; }

        public Guid? LogoMediaId { get; set; }

        [StringLength(200, ErrorMessage = "متن جایگزین (alt) لوگو نباید بیشتر از ۲۰۰ کاراکتر باشد.")]
        public string? LogoAlt { get; set; }

        public bool RemoveLogo { get; set; }

        public bool? IsActive { get; set; }

        [Required(ErrorMessage = "نسخه‌ی رکورد (rowVersion) الزامی است.")]
        public byte[] RowVersion { get; set; } = null!;
    }
}