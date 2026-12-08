using Shop_API.DTOs.DownloadDTOs;

namespace Shop_API.Logics.IServices.IProductServices
{
    public interface IProductFileService
    {
        Task<IReadOnlyList<ProductFileDto>> GetAsync(int productId, CancellationToken cancellationToken = default);

        Task<ProductFileDto> UploadAsync(int productId, UploadProductFileDto dto, CancellationToken cancellationToken = default);

        Task<ProductFileDto> AddLinkAsync(int productId, AddProductLinkDto dto, CancellationToken cancellationToken = default);

        Task DeleteAsync(int productId, int fileId, CancellationToken cancellationToken = default);
    }
}
