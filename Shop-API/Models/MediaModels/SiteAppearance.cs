using Shop_API.Models.MediaModels;

namespace Shop_API.Models.SettingModels
{
    public class SiteAppearance
    {
        public const int SingletonId = 1;

        public int Id { get; set; } = SingletonId;

        public Guid? LogoMediaId { get; set; }

        public Media? LogoMedia { get; set; }

        public string? LogoAlt { get; set; }

        public Guid? FaviconMediaId { get; set; }

        public Media? FaviconMedia { get; set; }

        public string LightColors { get; set; } = "{}";

        public string DarkColors { get; set; } = "{}";

        public string? EnamadId { get; set; }

        public string? EnamadAuthCode { get; set; }

        public bool EnamadEnabled { get; set; }

        public string? EnamadVerificationCode { get; set; }

        public int? UpdatedByUserId { get; set; }

        public DateTime UpdatedAt { get; set; }

        public byte[] RowVersion { get; set; } = null!;
    }
}