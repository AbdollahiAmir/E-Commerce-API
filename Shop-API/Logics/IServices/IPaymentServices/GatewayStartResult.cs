namespace Shop_API.Logics.IServices.IPaymentServices
{
    public sealed record GatewayStartResult(string Authority, string PaymentUrl);
}
