using Shop_API.DTOs.ProductDTOs;

namespace Shop_API.Logics.IServices.IProductServices
{
    public interface IProductImageService
    {
        Task<ProductImageDto> AddAsync(int productId, AddProductImageDto dto, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<ProductImageDto>> GetAllAsync(int productId, CancellationToken cancellationToken = default);

        Task<ProductImageDto> EditAsync(int productId, int imageId, EditProductImageDto dto, CancellationToken cancellationToken = default);

        Task DeleteAsync(int productId, int imageId, CancellationToken cancellationToken = default);
    }
}