using Shop_API.DTOs.MediaDTOs;
using Shop_API.DTOs.SeoDTOs;

namespace Shop_API.Logics.IServices.ISeoServices
{
    public interface ISeoService
    {
        Task<PagedResult<SeoListItemDto>> GetPagedAsync(SeoTarget target, int page, int pageSize, string? search, bool onlyIncomplete, CancellationToken cancellationToken = default);

        Task<SeoDto> GetByIdAsync(SeoTarget target, int id, CancellationToken cancellationToken = default);

        Task<SeoDto> UpdateAsync(SeoTarget target, int id, SaveSeoDto dto, CancellationToken cancellationToken = default);

        Task UpdateProductImageAltAsync(int imageId, SaveAltDto dto, CancellationToken cancellationToken = default);

        Task UpdateVariantImageAltAsync(int imageId, SaveAltDto dto, CancellationToken cancellationToken = default);

        Task UpdateBrandLogoAltAsync(int brandId, SaveAltDto dto, CancellationToken cancellationToken = default);

        Task UpdateCategoryImageAltAsync(int categoryId, SaveAltDto dto, CancellationToken cancellationToken = default);

        Task UpdateBlogCoverAltAsync(int postId, SaveAltDto dto, CancellationToken cancellationToken = default);
    }
}