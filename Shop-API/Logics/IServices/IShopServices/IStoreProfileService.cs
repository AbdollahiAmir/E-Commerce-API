using Shop_API.DTOs.SiteDTOs;

namespace Shop_API.Logics.IServices.IShopServices
{
    public interface IStoreProfileService
    {
        Task<StoreProfileDto> GetAsync(CancellationToken cancellationToken = default);

        Task<PublicStoreProfileDto> GetPublicAsync(CancellationToken cancellationToken = default);

        Task<StoreProfileDto> EditAsync(EditStoreProfileDto dto, int adminId, CancellationToken cancellationToken = default);
    }
}
