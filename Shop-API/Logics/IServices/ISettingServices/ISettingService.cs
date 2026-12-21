using Shop_API.DTOs.SettingDTOs;

namespace Shop_API.Logics.IServices.ISettingServices
{
    public interface ISettingService
    {
        Task<int> GetValueAsync(string key, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<SettingDto>> GetAllAsync(CancellationToken cancellationToken = default);

        Task<SettingDto> EditAsync(string key, int value, int adminId, CancellationToken cancellationToken = default);
    }
}