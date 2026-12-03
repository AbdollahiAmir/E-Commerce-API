using Shop_API.DTOs.BlogDTOs;
using Shop_API.DTOs.MediaDTOs;

namespace Shop_API.Logics.IServices.IBlogServices
{
    public interface IBlogTaxonomyService
    {
        Task<List<BlogCategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken = default);

        Task<BlogCategoryDto> GetCategoryAsync(int id, CancellationToken cancellationToken = default);

        Task<BlogCategoryDto> CreateCategoryAsync(SaveBlogCategoryDto dto, CancellationToken cancellationToken = default);

        Task<BlogCategoryDto> EditCategoryAsync(int id, EditBlogCategoryDto dto, CancellationToken cancellationToken = default);

        Task DeleteCategoryAsync(int id, CancellationToken cancellationToken = default);

        Task<PagedResult<BlogTagDto>> GetTagsAsync(int page, int pageSize, string? search, CancellationToken cancellationToken = default);

        Task DeleteTagAsync(int id, CancellationToken cancellationToken = default);

        Task<List<PublicBlogCategoryDto>> GetPublicCategoriesAsync(CancellationToken cancellationToken = default);

        Task<List<PublicBlogTagDto>> GetPublicTagsAsync(int limit, CancellationToken cancellationToken = default);
    }
}
