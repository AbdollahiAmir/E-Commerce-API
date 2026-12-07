using Shop_API.DTOs.CartDTOs;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.DTOs.OrderDTOs;
using Shop_API.DTOs.ShippingDTOs;
using Shop_API.Models.OrderModels;

namespace Shop_API.Logics.IServices.IShopServices
{
    public interface IOrderService
    {
        Task<CheckoutPreviewDto> PreviewAsync(int userId, int addressId, string? discountCode, CancellationToken cancellationToken = default);

        Task<OrderDto> CreateAsync(int userId, CreateOrderDto dto, CancellationToken cancellationToken = default);

        Task<PagedResult<OrderListDto>> GetPagedAsync(int? userId, int page, int pageSize, OrderStatus? status, bool? refundRequired, OrderSearchDto? search, CancellationToken cancellationToken = default);

        Task<OrderDto> GetByIdAsync(int? userId, int id, CancellationToken cancellationToken = default);

        Task<OrderDto> CancelByCustomerAsync(int userId, int id, CancellationToken cancellationToken = default);

        Task<OrderDto> ChangeStatusAsync(int id, int adminId, EditOrderStatusDto dto, CancellationToken cancellationToken = default);

        Task<OrderDto> EditTrackingCodeAsync(int id, int adminId, EditTrackingCodeDto dto, CancellationToken cancellationToken = default);

        Task<OrderDto> MarkRefundedAsync(int id, int paymentId, int adminId, MarkRefundedDto dto, CancellationToken cancellationToken = default);

        Task ExpireAsync(int id, CancellationToken cancellationToken = default);
    }
}
