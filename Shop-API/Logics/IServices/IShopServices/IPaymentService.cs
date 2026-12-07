using Shop_API.DTOs.CartDTOs;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.DTOs.OrderDTOs;
using Shop_API.DTOs.ShippingDTOs;
using Shop_API.Models.OrderModels;

namespace Shop_API.Logics.IServices.IShopServices
{
    public interface IPaymentService
    {
        Task<StartPaymentDto> StartAsync(int userId, int orderId, CancellationToken cancellationToken = default);

        Task<PaymentResultDto> HandleCallbackAsync(string authority, CancellationToken cancellationToken = default);

        Task ProcessExpiredOrdersAsync(CancellationToken cancellationToken = default);
    }
}
