using Shop_API.DTOs.BlogDTOs;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.Models.BlogModels;

namespace Shop_API.Logics.IServices.IBlogServices
{
    public interface IBlogService
    {
        Task<BlogPostDto> CreateAsync(int actorId, SaveBlogPostDto dto, CancellationToken cancellationToken = default);

        Task<BlogPostDto> EditAsync(int actorId, int id, EditBlogPostDto dto, CancellationToken cancellationToken = default);

        Task<BlogPostDto> PublishAsync(int actorId, int id, CancellationToken cancellationToken = default);

        Task<BlogPostDto> UnpublishAsync(int actorId, int id, CancellationToken cancellationToken = default);

        Task DeleteAsync(int actorId, int id, CancellationToken cancellationToken = default);

        Task<BlogPostDto> RestoreAsync(int actorId, int id, CancellationToken cancellationToken = default);

        Task PermanentDeleteAsync(int actorId, int id, CancellationToken cancellationToken = default);

        Task<PagedResult<BlogPostListDto>> GetPagedAsync(int actorId, int page, int pageSize, string? search, BlogPostStatus? status, bool mine, bool trash, CancellationToken cancellationToken = default);

        Task<BlogPostDto> GetByIdAsync(int actorId, int id, CancellationToken cancellationToken = default);

        Task<PagedResult<PublicBlogPostListDto>> GetPublishedPagedAsync(int page, int pageSize, string? search, CancellationToken cancellationToken = default);

        Task<PublicBlogPostDto> GetPublishedBySlugAsync(string slug, CancellationToken cancellationToken = default);
    }
}
