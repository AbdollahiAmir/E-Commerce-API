using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.SiteDTOs
{
    public class SocialLinkDto
    {
        [Required(ErrorMessage = "نوع شبکه‌ی اجتماعی الزامی است.")]
        public string Platform { get; set; } = null!;

        [Required(ErrorMessage = "نشانی شبکه‌ی اجتماعی الزامی است.")]
        [StringLength(300, ErrorMessage = "نشانی شبکه‌ی اجتماعی نباید بیشتر از ۳۰۰ کاراکتر باشد.")]
        public string Url { get; set; } = null!;
    }

    public class SocialPlatformDto
    {
        public string Key { get; set; } = null!;

        public string DisplayName { get; set; } = null!;
    }

    public class StoreProfileDto
    {
        public string Name { get; set; } = string.Empty;

        public string? ShortName { get; set; }

        public string? Tagline { get; set; }

        public string? ShortDescription { get; set; }

        public string? Domain { get; set; }

        public string? BaseUrl { get; set; }

        public string? Phone { get; set; }

        public string? Email { get; set; }

        public string? Address { get; set; }

        public string? ResponseHours { get; set; }

        public IReadOnlyList<SocialLinkDto> SocialLinks { get; set; } = [];

        public IReadOnlyList<SocialPlatformDto> AvailablePlatforms { get; set; } = [];

        public DateTime? UpdatedAt { get; set; }

        public string RowVersion { get; set; } = null!;
    }

    public class PublicStoreProfileDto
    {
        public string Name { get; set; } = string.Empty;

        public string? ShortName { get; set; }

        public string? Tagline { get; set; }

        public string? ShortDescription { get; set; }

        public string? Domain { get; set; }

        public string? BaseUrl { get; set; }

        public string? Phone { get; set; }

        public string? Email { get; set; }

        public string? Address { get; set; }

        public string? ResponseHours { get; set; }

        public IReadOnlyList<SocialLinkDto> SocialLinks { get; set; } = [];
    }

    public class EditStoreProfileDto
    {
        [Required(ErrorMessage = "نام فروشگاه الزامی است.")]
        [StringLength(120, ErrorMessage = "نام فروشگاه نباید بیشتر از ۱۲۰ کاراکتر باشد.")]
        public string Name { get; set; } = null!;

        [StringLength(40, ErrorMessage = "نام کوتاه نباید بیشتر از ۴۰ کاراکتر باشد.")]
        public string? ShortName { get; set; }

        [StringLength(150, ErrorMessage = "شعار نباید بیشتر از ۱۵۰ کاراکتر باشد.")]
        public string? Tagline { get; set; }

        [StringLength(300, ErrorMessage = "توضیح کوتاه نباید بیشتر از ۳۰۰ کاراکتر باشد.")]
        public string? ShortDescription { get; set; }

        [StringLength(300, ErrorMessage = "دامنه بیش از حد طولانی است.")]
        public string? Domain { get; set; }

        [StringLength(40, ErrorMessage = "شماره‌ی تلفن بیش از حد طولانی است.")]
        public string? Phone { get; set; }

        [StringLength(254, ErrorMessage = "ایمیل بیش از حد طولانی است.")]
        public string? Email { get; set; }

        [StringLength(500, ErrorMessage = "نشانی نباید بیشتر از ۵۰۰ کاراکتر باشد.")]
        public string? Address { get; set; }

        [StringLength(200, ErrorMessage = "ساعات پاسخ‌گویی نباید بیشتر از ۲۰۰ کاراکتر باشد.")]
        public string? ResponseHours { get; set; }

        public List<SocialLinkDto>? SocialLinks { get; set; }

        [Required(ErrorMessage = "نسخه‌ی رکورد (rowVersion) الزامی است.")]
        public string RowVersion { get; set; } = null!;
    }
}
