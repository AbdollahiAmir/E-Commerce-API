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
}
