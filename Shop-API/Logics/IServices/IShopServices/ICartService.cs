using Shop_API.DTOs.CartDTOs;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.DTOs.OrderDTOs;
using Shop_API.DTOs.ShippingDTOs;
using Shop_API.Models.OrderModels;

namespace Shop_API.Logics.IServices.IShopServices
{
    public interface ICartService
    {
        Task<CartDto> GetAsync(int userId, CancellationToken cancellationToken = default);

        Task<CartDto> SetItemAsync(int userId, int variantId, int quantity, CancellationToken cancellationToken = default);

        Task<CartDto> RemoveItemAsync(int userId, int variantId, CancellationToken cancellationToken = default);

        Task ClearAsync(int userId, CancellationToken cancellationToken = default);

        Task<MergeCartResultDto> MergeAsync(int userId, MergeCartDto dto, CancellationToken cancellationToken = default);
    }
}
