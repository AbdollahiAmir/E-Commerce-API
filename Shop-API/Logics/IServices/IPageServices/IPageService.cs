using Shop_API.DTOs.MediaDTOs;
using Shop_API.DTOs.PageDTOs;

namespace Shop_API.Logics.IServices.IPageServices
{
    public interface IPageService
    {
        Task<PagedResult<AdminPageListDto>> GetPagedAsync(int page, int pageSize, string? search, string? status, string? kind, CancellationToken cancellationToken = default);

        Task<AdminPageDto> CreateAsync(int actorId, SavePageDto dto, CancellationToken cancellationToken = default);

        Task<AdminPageDto> SaveLockedContentAsync(int actorId, int id, SaveLockedPageContentDto dto, CancellationToken cancellationToken = default);

        Task DeleteAsync(int id, CancellationToken cancellationToken = default);

        Task<AdminPageDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);

        Task<AdminPageDto> EditAsync(int actorId, int id, EditPageDto dto, CancellationToken cancellationToken = default);

        Task<AdminPageDto> SetPublishedAsync(int actorId, int id, bool publish, byte[]? rowVersion, CancellationToken cancellationToken = default);

        Task<PublicPageDto> PreviewAsync(SavePageDto dto, CancellationToken cancellationToken = default);

        Task<PublicPageResultDto> GetPublicAsync(string slug, string? ifNoneMatch, CancellationToken cancellationToken = default);

        Task<List<PageSlugDto>> GetPublishedSlugsAsync(CancellationToken cancellationToken = default);

        Task<List<PageMenuItemDto>> GetMenuAsync(CancellationToken cancellationToken = default);

        PageConfigDto GetConfig();
    }

    public interface IContactMessageService
    {
        Task SubmitAsync(SubmitContactMessageDto dto, string? ipAddress, string? userAgent, CancellationToken cancellationToken = default);

        Task<PagedResult<ContactMessageDto>> GetPagedAsync(int page, int pageSize, bool? isRead, string? search, CancellationToken cancellationToken = default);

        Task<ContactMessageDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);

        Task<ContactMessageDto> SetReadAsync(int actorId, int id, bool isRead, CancellationToken cancellationToken = default);

        Task<int> GetUnreadCountAsync(CancellationToken cancellationToken = default);

        Task DeleteAsync(int id, CancellationToken cancellationToken = default);
    }
}
