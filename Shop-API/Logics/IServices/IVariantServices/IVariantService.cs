using Shop_API.DTOs.MediaDTOs;
using Shop_API.DTOs.VariantDTOs;
using Shop_API.Models.ProductModels;
using Shop_API.Models.VariantModels;

namespace Shop_API.Logics.IServices.IVariantServices
{
    public interface IVariantService
    {
        Task<VariantDto> CreateAsync(CreateVariantDto dto, CancellationToken cancellationToken = default);

        Task<string> GenerateUniqueSkuAsync(ISet<string>? reserved, CancellationToken cancellationToken = default);

        Task<List<VariantDto>> CreateBatchAsync(int productId, List<CreateVariantDto> items, CancellationToken cancellationToken = default);

        Task<List<ProductVariant>> BuildVariantsAsync(IReadOnlyList<CreateVariantDto> items, CancellationToken cancellationToken = default);

        Task<PagedResult<VariantListDto>> GetPagedAsync(int page, int pageSize, string? search, int? productId, bool? isActive, CancellationToken cancellationToken = default);

        Task<VariantDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

        Task<VariantDto> EditAsync(int id, EditVariantDto dto, CancellationToken cancellationToken = default);

        Task<VariantDto> AdjustStockAsync(int id, int delta, CancellationToken cancellationToken = default);

        Task DeleteAsync(int id, CancellationToken cancellationToken = default);
    }
}
