namespace Shop_API.Logics.IServices.IPaymentServices
{
    public interface IPaymentGateway
    {
        Task<GatewayStartResult> StartAsync(long amount, int orderId, string mobile, CancellationToken cancellationToken = default);

        Task<GatewayVerifyResult> VerifyAsync(string authority, long amount, CancellationToken cancellationToken = default);
    }
}
