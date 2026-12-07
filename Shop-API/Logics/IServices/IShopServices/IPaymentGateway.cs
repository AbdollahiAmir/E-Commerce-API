namespace Shop_API.Logics.IServices.IShopServices
{
    public interface IPaymentGateway
    {
        Task<GatewayStartResult> StartAsync(long amount, int orderId, string mobile, CancellationToken cancellationToken = default);

        Task<GatewayVerifyResult> VerifyAsync(string authority, long amount, CancellationToken cancellationToken = default);
    }
}
