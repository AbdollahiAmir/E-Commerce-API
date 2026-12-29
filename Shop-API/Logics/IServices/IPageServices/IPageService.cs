using Shop_API.DTOs.MediaDTOs;
using Shop_API.DTOs.PageDTOs;

namespace Shop_API.Logics.IServices.IPageServices
{
    public interface IPageService
    {
        Task<PagedResult<AdminPageListDto>> GetPagedAsync(int page, int pageSize, string? search, string? type, bool? isActive, CancellationToken cancellationToken = default);
        Task<AdminPageDto> CreateAsync(int actorId, SavePageDto dto, CancellationToken cancellationToken = default);
        Task DeleteAsync(int id, CancellationToken cancellationToken = default);
        Task<AdminPageDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
        Task<AdminPageDto> EditAsync(int actorId, int id, EditPageDto dto, CancellationToken cancellationToken = default);
        Task<AdminPageDto> SetActiveAsync(int actorId, int id, bool isActive, CancellationToken cancellationToken = default);
        Task<PublicPageDto> GetPublicAsync(string slug, CancellationToken cancellationToken = default);
        Task<PublicPageDto> GetSystemPublicAsync(string systemKey, CancellationToken cancellationToken = default);
        Task<List<PageSlugDto>> GetPublishedSlugsAsync(CancellationToken cancellationToken = default);
        Task<List<PageMenuItemDto>> GetMenuAsync(CancellationToken cancellationToken = default);
        PageConfigDto GetConfig();
    }
}