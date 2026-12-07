namespace Shop_API.Logics.IServices.IShopServices
{
    public sealed record GatewayVerifyResult(bool IsPaid, long? RefId, string? CardPan);
}
