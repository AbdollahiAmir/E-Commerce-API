namespace Shop_API.Logics.IServices.IDiscountServices
{
    public sealed record DiscountLine(int VariantId, int ProductId, decimal UnitPrice, int Quantity);
}
