using Shop_API.DTOs.MediaDTOs;
using Shop_API.DTOs.StoreDTOs;

namespace Shop_API.Logics.IServices.IStoreServices
{
    public interface IStoreService
    {
        Task<PagedResult<StoreProductListDto>> GetProductsAsync(int page, int pageSize, string? search, string? categorySlug, string? brandSlug, decimal? minPrice, decimal? maxPrice, bool inStockOnly, string? sort, IReadOnlyList<string>? attributes, CancellationToken cancellationToken = default);

        Task<StoreFiltersDto> GetFiltersAsync(string? categorySlug, CancellationToken cancellationToken = default);

        Task<List<StoreCategoryDto>> GetBlockCategoriesAsync(string mode, IReadOnlyList<int> categoryIds, int count, CancellationToken cancellationToken = default);

        Task<List<StoreProductListDto>> GetBlockProductsAsync(string mode, IReadOnlyList<int> productIds, int? categoryId, int count, CancellationToken cancellationToken = default);

        Task<StoreProductDto> GetProductAsync(string slug, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<StoreBrandDto>> GetBrandsAsync(CancellationToken cancellationToken = default);

        Task<StoreBrandDto> GetBrandAsync(string slug, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<StoreCategoryDto>> GetCategoryTreeAsync(CancellationToken cancellationToken = default);

        Task<StoreCategoryDto> GetCategoryAsync(string slug, CancellationToken cancellationToken = default);
    }
}
