using Shop_API.DTOs.PageDTOs;

namespace Shop_API.Logics.IServices.IPageServices
{
    public interface IStaticPageService
    {
        IReadOnlyList<string> GetKeys();

        Task<StaticPageContentDto> GetAsync(string pageKey, CancellationToken cancellationToken = default);

        Task<StaticPageContentDto> SaveAsync(int actorId, string pageKey, SaveStaticPageContentDto dto, CancellationToken cancellationToken = default);

        Task<PublicStaticPageResultDto> GetPublicAsync(string pageKey, string? ifNoneMatch, CancellationToken cancellationToken = default);
    }
}
