using Shop_API.DTOs.ShippingDTOs;

namespace Shop_API.Logics.IServices.IShippingServices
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
