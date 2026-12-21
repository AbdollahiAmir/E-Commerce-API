namespace Shop_API.Logics.Helpers.VariantHelpers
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
        bool IsSellable,
        bool IsDownloadable,
        decimal? CostPrice,
        int? DownloadLimit,
        int? DownloadExpiryDays);
}
