namespace Shop_API.Logics.IServices.IShopServices
{
    public sealed record GatewayStartResult(string Authority, string PaymentUrl);

    public sealed record GatewayVerifyResult(bool IsPaid, long? RefId, string? CardPan);

    public interface IPaymentGateway
    {
        Task<GatewayStartResult> StartAsync(long amount, int orderId, string mobile, CancellationToken cancellationToken = default);

        Task<GatewayVerifyResult> VerifyAsync(string authority, long amount, CancellationToken cancellationToken = default);
    }
}
