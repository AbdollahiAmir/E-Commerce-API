using Shop_API.DTOs.BlogDTOs;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.Models.BlogModels;

namespace Shop_API.Logics.IServices.IBlogServices
{
    public interface IBlogCommentService
    {
        Task<PagedResult<PublicBlogCommentDto>> GetPublicAsync(string slug, int page, int pageSize, CancellationToken cancellationToken = default);

        Task<BlogCommentCreatedDto> CreateAsync(int userId, string slug, SaveBlogCommentDto dto, CancellationToken cancellationToken = default);

        Task<PagedResult<BlogCommentAdminDto>> GetPagedAsync(int page, int pageSize, BlogCommentStatus? status, int? postId, string? search, CancellationToken cancellationToken = default);

        Task<BlogCommentAdminDto> ApproveAsync(int adminId, int id, CancellationToken cancellationToken = default);

        Task<BlogCommentAdminDto> RejectAsync(int adminId, int id, CancellationToken cancellationToken = default);

        Task DeleteAsync(int id, CancellationToken cancellationToken = default);
    }
}
