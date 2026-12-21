using Shop_API.DTOs.DownloadDTOs;

namespace Shop_API.Logics.IServices.IDownloadServices
{
    public interface IProductFileService
    {
        Task<IReadOnlyList<ProductFileDto>> GetAsync(int productId, CancellationToken cancellationToken = default);

        Task<ProductFileDto> AttachAsync(int productId, AttachProductFileDto dto, CancellationToken cancellationToken = default);

        Task<ProductFileDto> AddLinkAsync(int productId, AddProductLinkDto dto, CancellationToken cancellationToken = default);

        Task<ProductFileDto> UpdateAsync(int productId, int fileId, UpdateProductFileDto dto, CancellationToken cancellationToken = default);

        Task DeleteAsync(int productId, int fileId, CancellationToken cancellationToken = default);
    }
}
