using Shop_API.DTOs.OrderDTOs;

namespace Shop_API.Logics.IServices.IPaymentServices
{
    public interface IPaymentService
    {
        Task<StartPaymentDto> StartAsync(int userId, int orderId, CancellationToken cancellationToken = default);

        Task<PaymentResultDto> HandleCallbackAsync(string authority, CancellationToken cancellationToken = default);

        Task ProcessExpiredOrdersAsync(CancellationToken cancellationToken = default);
    }
}
