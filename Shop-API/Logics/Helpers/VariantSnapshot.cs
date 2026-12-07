using Microsoft.EntityFrameworkCore;
using Shop_API.Data;
using Shop_API.Exceptions;

namespace Shop_API.Logics.Helpers
{
    public sealed record VariantSnapshot(
        int Id,
        int ProductId,
        string ProductName,
        string Sku,
        string? Title,
        Guid? ImageMediaId,
        decimal Price,
        int Stock,
        bool IsSellable);
}
