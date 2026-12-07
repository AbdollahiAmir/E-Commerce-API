using Shop_API.DTOs.CartDTOs;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.DTOs.OrderDTOs;
using Shop_API.DTOs.ShippingDTOs;
using Shop_API.Models.OrderModels;

namespace Shop_API.Logics.IServices.IShopServices
{
    public interface IAddressService
    {
        Task<IReadOnlyList<AddressDto>> GetAllAsync(int userId, CancellationToken cancellationToken = default);

        Task<AddressDto> GetByIdAsync(int userId, int id, CancellationToken cancellationToken = default);

        Task<AddressDto> CreateAsync(int userId, CreateAddressDto dto, CancellationToken cancellationToken = default);

        Task<AddressDto> EditAsync(int userId, int id, EditAddressDto dto, CancellationToken cancellationToken = default);

        Task DeleteAsync(int userId, int id, CancellationToken cancellationToken = default);
    }
}
