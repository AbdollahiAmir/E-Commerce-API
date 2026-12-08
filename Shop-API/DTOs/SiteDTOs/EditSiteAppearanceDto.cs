using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.SiteDTOs
{
    public class EditSiteAppearanceDto
    {
        public Guid? LogoMediaId { get; set; }

        [StringLength(200, ErrorMessage = "متن جایگزین (alt) لوگو نباید بیشتر از ۲۰۰ کاراکتر باشد.")]
        public string? LogoAlt { get; set; }

        public bool RemoveLogo { get; set; }

        public Guid? FaviconMediaId { get; set; }

        public bool RemoveFavicon { get; set; }

        [StringLength(2000, ErrorMessage = "کد اینماد بیش از حد طولانی است.")]
        public string? EnamadCode { get; set; }

        public bool RemoveEnamad { get; set; }

        public bool? EnamadEnabled { get; set; }

        [RegularExpression("^[0-9]{0,50}$", ErrorMessage = "کد تأیید اینماد فقط باید شامل عدد باشد.")]
        public string? EnamadVerificationCode { get; set; }

        [Required(ErrorMessage = "نسخه‌ی رکورد (rowVersion) الزامی است.")]
        public string RowVersion { get; set; } = null!;
    }
}