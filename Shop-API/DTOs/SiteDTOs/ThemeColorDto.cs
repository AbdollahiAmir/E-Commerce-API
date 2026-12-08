namespace Shop_API.DTOs.SiteDTOs
{
    public class ThemeColorDto
    {
        public string Key { get; set; } = null!;

        public string DisplayName { get; set; } = null!;

        public string Group { get; set; } = null!;

        public string Light { get; set; } = null!;

        public string Dark { get; set; } = null!;

        public string DefaultLight { get; set; } = null!;

        public string DefaultDark { get; set; } = null!;
    }
}