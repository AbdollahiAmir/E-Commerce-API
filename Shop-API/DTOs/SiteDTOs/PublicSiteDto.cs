namespace Shop_API.DTOs.SiteDTOs
{
    public class PublicSiteDto
    {
        public Guid? LogoMediaId { get; set; }

        public string? LogoAlt { get; set; }

        public Guid? FaviconMediaId { get; set; }

        public IReadOnlyDictionary<string, string> LightColors { get; set; } = null!;

        public IReadOnlyDictionary<string, string> DarkColors { get; set; } = null!;

        public EnamadDto? Enamad { get; set; }

        public string? EnamadVerificationCode { get; set; }

        public PublicStoreProfileDto? Profile { get; set; }
    }
}
