using Shop_API.DTOs.DownloadDTOs;

namespace Shop_API.Logics.IServices.IProductServices
{
    public interface IProductFileService
    {
        Task<IReadOnlyList<ProductFileDto>> GetAsync(int productId, CancellationToken cancellationToken = default);

        Task<ProductFileDto> UploadAsync(int productId, UploadProductFileDto dto, CancellationToken cancellationToken = default);

        Task<ProductFileDto> AddLinkAsync(int productId, AddProductLinkDto dto, CancellationToken cancellationToken = default);

        Task<ProductFileDto> UpdateAsync(int productId, int fileId, UpdateProductFileDto dto, CancellationToken cancellationToken = default);

        Task DeleteAsync(int productId, int fileId, CancellationToken cancellationToken = default);

        Task<(Stream Stream, string FileName)> OpenAsync(int productId, int fileId, CancellationToken cancellationToken = default);

        ProductFileSettingsDto GetSettings();

        Task<int> CleanupOrphansAsync(TimeSpan minAge, CancellationToken cancellationToken = default);
    }
}
