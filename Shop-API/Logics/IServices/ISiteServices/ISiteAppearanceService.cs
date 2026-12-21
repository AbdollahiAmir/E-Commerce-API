using Shop_API.DTOs.SiteDTOs;

namespace Shop_API.Logics.IServices.ISiteServices
{
    public interface ISiteAppearanceService
    {
        Task<SiteAppearanceDto> GetAsync(CancellationToken cancellationToken = default);

        Task<PublicSiteDto> GetPublicAsync(CancellationToken cancellationToken = default);

        Task<string> GetVersionAsync(CancellationToken cancellationToken = default);

        Task<string> GetThemeCssAsync(CancellationToken cancellationToken = default);

        Task<byte[]> GetFaviconPngAsync(int size, CancellationToken cancellationToken = default);

        Task<SiteAppearanceDto> EditAsync(EditSiteAppearanceDto dto, int adminId, CancellationToken cancellationToken = default);

        Task<SiteAppearanceDto> EditPaletteAsync(string mode, EditThemePaletteDto dto, int adminId, CancellationToken cancellationToken = default);

        Task<SiteAppearanceDto> ResetPaletteAsync(string mode, string rowVersion, int adminId, CancellationToken cancellationToken = default);
    }
}
