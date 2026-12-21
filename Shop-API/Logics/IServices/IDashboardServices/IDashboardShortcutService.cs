using Shop_API.DTOs.DashboardDTOs;

namespace Shop_API.Logics.IServices.IDashboardServices
{
    public interface IDashboardShortcutService
    {
        Task<List<ShortcutDto>> GetCatalogAsync(int userId, CancellationToken cancellationToken = default);

        Task<ShortcutSelectionDto> GetAsync(int userId, CancellationToken cancellationToken = default);

        Task<ShortcutSelectionDto> SaveAsync(int userId, IReadOnlyList<string> keys, CancellationToken cancellationToken = default);
    }
}
