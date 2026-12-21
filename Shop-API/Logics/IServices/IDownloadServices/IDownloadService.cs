using Shop_API.DTOs.DownloadDTOs;

namespace Shop_API.Logics.IServices.IDownloadServices
{
    public interface IDownloadService
    {
        Task<IReadOnlyList<PurchasedDownloadDto>> GetMineAsync(int userId, CancellationToken cancellationToken = default);

        Task<(string? ExternalUrl, string? Token)> CreateLinkAsync(int userId, int orderItemId, int fileId, CancellationToken cancellationToken = default);

        Task<(Stream Stream, string FileName)> OpenAsync(string token, CancellationToken cancellationToken = default);
    }
}
