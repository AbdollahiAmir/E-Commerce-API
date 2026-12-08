using Microsoft.EntityFrameworkCore;
using Shop_API.Data;
using Shop_API.DTOs.DownloadDTOs;
using Shop_API.Exceptions;
using Shop_API.Logics.Helpers;
using Shop_API.Logics.IServices.IProductServices;
using Shop_API.Models.OrderModels;
using Shop_API.Models.ProductModels;

namespace Shop_API.Logics.Services.ProductServices
{
    public class ProductFileService : IProductFileService
    {
        private const int MaxFilesPerProduct = 20;
        private const int MaxFileNameLength = 255;

        private readonly AppDbContext _context;
        private readonly IDownloadStorage _storage;

        public ProductFileService(AppDbContext context, IDownloadStorage storage)
        {
            _context = context;
            _storage = storage;
        }

        private static ProductFileDto ToDto(ProductFile file)
        {
            return new ProductFileDto
            {
                Id = file.Id,
                Title = file.Title,
                FileName = file.FileName,
                Size = file.Size,
                ExternalUrl = file.ExternalUrl,
                CreatedAt = file.CreatedAt
            };
        }

        private async Task EnsureDownloadableAsync(int productId, CancellationToken cancellationToken)
        {
            var type = await _context.Products
                .Where(p => p.Id == productId)
                .Select(p => (ProductType?)p.Type)
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundException("محصول مورد نظر یافت نشد.");

            if (type != ProductType.Downloadable)
            {
                throw new ConflictException("فایل فقط برای محصول دانلودی ثبت می‌شود.");
            }

            if (await _context.ProductFiles.CountAsync(f => f.ProductId == productId, cancellationToken) >= MaxFilesPerProduct)
            {
                throw new ConflictException($"هر محصول حداکثر {MaxFilesPerProduct} فایل دارد.");
            }
        }

        private async Task<ProductFileDto> AddAsync(ProductFile file, CancellationToken cancellationToken)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            await _context.LockProductAsync(file.ProductId, cancellationToken);

            await EnsureDownloadableAsync(file.ProductId, cancellationToken);

            _context.ProductFiles.Add(file);

            await _context.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return ToDto(file);
        }

        public async Task<IReadOnlyList<ProductFileDto>> GetAsync(int productId, CancellationToken cancellationToken = default)
        {
            var files = await _context.ProductFiles
                .AsNoTracking()
                .Where(f => f.ProductId == productId)
                .OrderBy(f => f.Id)
                .ToListAsync(cancellationToken);

            return files.Select(ToDto).ToList();
        }

        public async Task<ProductFileDto> UploadAsync(int productId, UploadProductFileDto dto, CancellationToken cancellationToken = default)
        {
            await EnsureDownloadableAsync(productId, cancellationToken);

            var name = Path.GetFileName(dto.File.FileName.Replace('\\', '/'));

            if (name.Length > MaxFileNameLength)
            {
                name = name[^MaxFileNameLength..];
            }

            var key = await _storage.SaveAsync(dto.File, cancellationToken);

            try
            {
                return await AddAsync(new ProductFile
                {
                    ProductId = productId,
                    Title = dto.Title.Trim(),
                    StorageKey = key,
                    FileName = name,
                    Size = dto.File.Length,
                    CreatedAt = DateTime.UtcNow
                }, cancellationToken);
            }
            catch
            {
                _storage.Delete(key);

                throw;
            }
        }

        public Task<ProductFileDto> AddLinkAsync(int productId, AddProductLinkDto dto, CancellationToken cancellationToken = default)
        {
            if (!Uri.TryCreate(dto.Url.Trim(), UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
            {
                throw new ArgumentException("نشانی فایل باید یک آدرس کامل http یا https باشد.");
            }

            return AddAsync(new ProductFile
            {
                ProductId = productId,
                Title = dto.Title.Trim(),
                ExternalUrl = uri.AbsoluteUri,
                CreatedAt = DateTime.UtcNow
            }, cancellationToken);
        }

        public async Task DeleteAsync(int productId, int fileId, CancellationToken cancellationToken = default)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            await _context.LockProductAsync(productId, cancellationToken);

            var file = await _context.ProductFiles.FirstOrDefaultAsync(f => f.Id == fileId && f.ProductId == productId, cancellationToken)
                ?? throw new NotFoundException("فایل مورد نظر یافت نشد.");

            var isLast = !await _context.ProductFiles.AnyAsync(f => f.ProductId == productId && f.Id != fileId, cancellationToken);

            if (isLast && await _context.OrderItems.AnyAsync(i => i.ProductId == productId && i.IsDownloadable
                && i.Order.Status != OrderStatus.Cancelled && i.Order.Status != OrderStatus.Expired, cancellationToken))
            {
                throw new ConflictException("این محصول فروخته شده و آخرین فایل آن قابل حذف نیست. ابتدا فایل جایگزین را اضافه کنید.");
            }

            await _context.DownloadRecords.Where(r => r.ProductFileId == fileId).ExecuteDeleteAsync(cancellationToken);

            _context.ProductFiles.Remove(file);

            await _context.SaveChangesAsync(cancellationToken);

            var now = DateTime.UtcNow;

            await _context.Products
                .Where(p => p.Id == productId && p.IsActive && !p.Files.Any())
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(p => p.IsActive, false)
                    .SetProperty(p => p.UpdatedAt, (DateTime?)now), cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            if (file.StorageKey != null)
            {
                _storage.Delete(file.StorageKey);
            }
        }
    }
}
