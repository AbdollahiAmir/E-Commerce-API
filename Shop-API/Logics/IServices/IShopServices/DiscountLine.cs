using Shop_API.DTOs.DiscountDTOs;
using Shop_API.DTOs.MediaDTOs;

namespace Shop_API.Logics.IServices.IShopServices
{
    public sealed record DiscountLine(int VariantId, int ProductId, decimal UnitPrice, int Quantity);
}
