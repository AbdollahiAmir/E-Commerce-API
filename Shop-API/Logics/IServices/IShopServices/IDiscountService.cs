using Shop_API.DTOs.DiscountDTOs;
using Shop_API.DTOs.MediaDTOs;

namespace Shop_API.Logics.IServices.IShopServices
{
    public sealed record DiscountLine(int VariantId, int ProductId, decimal UnitPrice, int Quantity);

    public sealed record DiscountApplication(int DiscountId, string Code, decimal Amount, IReadOnlyDictionary<int, decimal> LineAmounts);

    public interface IDiscountService
    {
        Task<DiscountApplication?> ApplyAsync(int userId, string? code, IReadOnlyList<DiscountLine> lines, bool lockForUse, CancellationToken cancellationToken = default);

        Task<DiscountDto> CreateAsync(int adminId, SaveDiscountDto dto, CancellationToken cancellationToken = default);

        Task<DiscountDto> EditAsync(int id, EditDiscountDto dto, CancellationToken cancellationToken = default);

        Task DeleteAsync(int id, CancellationToken cancellationToken = default);

        Task<PagedResult<DiscountListDto>> GetPagedAsync(int page, int pageSize, string? search, bool? isActive, CancellationToken cancellationToken = default);

        Task<PagedResult<CustomerLookupDto>> SearchCustomersAsync(string? search, int page, int pageSize, CancellationToken cancellationToken = default);

        Task<DiscountDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);

        Task<PagedResult<DiscountUsageDto>> GetUsagesAsync(int id, int page, int pageSize, CancellationToken cancellationToken = default);
    }
}
