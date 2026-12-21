namespace Shop_API.Logics.IServices.IDiscountServices
{
    public sealed record DiscountApplication(int DiscountId, string Code, decimal Amount, IReadOnlyDictionary<int, decimal> LineAmounts);
}
