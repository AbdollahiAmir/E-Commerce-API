using System.ComponentModel.DataAnnotations;

namespace Shop_API.Options
{
    public class ZarinpalOptions
    {
        public const string SectionName = "Zarinpal";

        [Required]
        [StringLength(36, MinimumLength = 36)]
        public string MerchantId { get; set; } = null!;

        public bool Sandbox { get; set; }

        [Required]
        [Url]
        public string CallbackUrl { get; set; } = null!;

        [Required]
        [RegularExpression("^(IRT|IRR)$")]
        public string Currency { get; set; } = "IRT";

        public string? ResultUrl { get; set; }
    }
}
