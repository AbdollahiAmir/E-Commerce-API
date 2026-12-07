using Shop_API.DTOs.DiscountDTOs;
using Shop_API.DTOs.MediaDTOs;

namespace Shop_API.Logics.IServices.IShopServices
{
    public sealed record DiscountApplication(int DiscountId, string Code, decimal Amount, IReadOnlyDictionary<int, decimal> LineAmounts);
}
