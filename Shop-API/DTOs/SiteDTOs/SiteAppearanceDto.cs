namespace Shop_API.DTOs.SiteDTOs
{
    public class SiteAppearanceDto
    {
        public Guid? LogoMediaId { get; set; }

        public string? LogoAlt { get; set; }

        public Guid? FaviconMediaId { get; set; }

        public IReadOnlyList<ThemeColorDto> Colors { get; set; } = [];

        public EnamadDto? Enamad { get; set; }

        public bool EnamadEnabled { get; set; }

        public string? EnamadVerificationCode { get; set; }

        public DateTime? UpdatedAt { get; set; }

        public string RowVersion { get; set; } = null!;
    }
}