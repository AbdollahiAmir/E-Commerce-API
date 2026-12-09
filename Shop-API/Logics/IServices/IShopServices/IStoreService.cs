using Shop_API.DTOs.MediaDTOs;
using Shop_API.DTOs.StoreDTOs;

namespace Shop_API.Logics.IServices.IShopServices
{
    public interface IStoreService
    {
        Task<PagedResult<StoreProductListDto>> GetProductsAsync(int page, int pageSize, string? search, string? categorySlug, string? brandSlug, decimal? minPrice, decimal? maxPrice, bool inStockOnly, string? sort, CancellationToken cancellationToken = default);

        Task<StoreProductDto> GetProductAsync(string slug, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<StoreBrandDto>> GetBrandsAsync(CancellationToken cancellationToken = default);

        Task<StoreBrandDto> GetBrandAsync(string slug, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<StoreCategoryDto>> GetCategoryTreeAsync(CancellationToken cancellationToken = default);

        Task<StoreCategoryDto> GetCategoryAsync(string slug, CancellationToken cancellationToken = default);
    }
}
