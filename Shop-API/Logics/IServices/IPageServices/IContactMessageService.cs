using Shop_API.DTOs.MediaDTOs;
using Shop_API.DTOs.PageDTOs;

namespace Shop_API.Logics.IServices.IPageServices
{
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
