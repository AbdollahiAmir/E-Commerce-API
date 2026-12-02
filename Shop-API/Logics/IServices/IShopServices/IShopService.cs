using Shop_API.DTOs.CartDTOs;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.DTOs.OrderDTOs;
using Shop_API.DTOs.ShippingDTOs;
using Shop_API.Models.OrderModels;

namespace Shop_API.Logics.IServices.IShopServices
{
    public interface ILocationService
    {
        Task<IReadOnlyList<ProvinceDto>> GetProvincesAsync(bool onlyActive, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<CityDto>> GetCitiesAsync(int provinceId, bool onlyActive, CancellationToken cancellationToken = default);

        Task<ProvinceDto> CreateProvinceAsync(CreateProvinceDto dto, CancellationToken cancellationToken = default);

        Task<ProvinceDto> EditProvinceAsync(int id, EditProvinceDto dto, CancellationToken cancellationToken = default);

        Task DeleteProvinceAsync(int id, CancellationToken cancellationToken = default);

        Task<CityDto> CreateCityAsync(CreateCityDto dto, CancellationToken cancellationToken = default);

        Task<CityDto> EditCityAsync(int id, EditCityDto dto, CancellationToken cancellationToken = default);

        Task DeleteCityAsync(int id, CancellationToken cancellationToken = default);
    }

    public interface IAddressService
    {
        Task<IReadOnlyList<AddressDto>> GetAllAsync(int userId, CancellationToken cancellationToken = default);

        Task<AddressDto> GetByIdAsync(int userId, int id, CancellationToken cancellationToken = default);

        Task<AddressDto> CreateAsync(int userId, CreateAddressDto dto, CancellationToken cancellationToken = default);

        Task<AddressDto> EditAsync(int userId, int id, EditAddressDto dto, CancellationToken cancellationToken = default);

        Task DeleteAsync(int userId, int id, CancellationToken cancellationToken = default);
    }

    public interface ICartService
    {
        Task<CartDto> GetAsync(int userId, CancellationToken cancellationToken = default);

        Task<CartDto> SetItemAsync(int userId, int variantId, int quantity, CancellationToken cancellationToken = default);

        Task<CartDto> RemoveItemAsync(int userId, int variantId, CancellationToken cancellationToken = default);

        Task ClearAsync(int userId, CancellationToken cancellationToken = default);

        Task<MergeCartResultDto> MergeAsync(int userId, MergeCartDto dto, CancellationToken cancellationToken = default);
    }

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

    public interface IPaymentService
    {
        Task<StartPaymentDto> StartAsync(int userId, int orderId, CancellationToken cancellationToken = default);

        Task<PaymentResultDto> HandleCallbackAsync(string authority, CancellationToken cancellationToken = default);

        Task ProcessExpiredOrdersAsync(CancellationToken cancellationToken = default);
    }
}