using Shop_API.DTOs.AnalyticsDTOs;
using Shop_API.Models.AnalyticsModels;

namespace Shop_API.Logics.IServices.IAnalyticsServices
{
    public interface IPageViewService
    {
        Task TrackAsync(PageType type, string slug, string viewerKey, string? userAgent, CancellationToken cancellationToken = default);

        Task CountAsync(PageType type, int targetId, CancellationToken cancellationToken = default);

        Task<PageViewTrendDto> GetTrendAsync(PageType? type, DateOnly? from, DateOnly? to, int? onlyAuthorId, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<PageViewItemDto>> GetTopAsync(PageType type, DateOnly? from, DateOnly? to, int limit, int? onlyAuthorId, CancellationToken cancellationToken = default);
    }
}
