namespace Shop_API.Logics.IServices.IPaymentServices
{
    public sealed record GatewayVerifyResult(bool IsPaid, long? RefId, string? CardPan);
}
