using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Shop_API.DTOs.DownloadDTOs;
using Shop_API.Data;
using Shop_API.Exceptions;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.FileHelpers;
using Shop_API.Logics.Helpers.ProductHelpers;
using Shop_API.Logics.IServices.IDownloadServices;
using Shop_API.Logics.IServices.IProductServices;
using Shop_API.Models.DownloadModels;
using Shop_API.Models.FileModels;
using Shop_API.Models.OrderModels;
using Shop_API.Models.ProductModels;

namespace Shop_API.Logics.Services.DownloadServices
{
    public class ProductFileService : IProductFileService
    {
        private const int MaxFilesPerProduct = 20;
        private const int MaxTitleLength = 200;

        private readonly AppDbContext _context;

        public ProductFileService(AppDbContext context)
        {
            _context = context;
        }

        private static ProductFileDto ToDto(ProductFile file, FileAsset? asset)
        {
            return new ProductFileDto
            {
                Id = file.Id,
                Title = file.Title,
                FileId = file.FileAssetId,
                FileName = asset?.OriginalFileName,
                Size = asset?.Size,
                ExternalUrl = file.ExternalUrl,
                CreatedAt = file.CreatedAt
            };
        }

        private static string ParseUrl(string value)
        {
            if (!Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
            {
                throw new ArgumentException("نشانی فایل باید یک آدرس کامل http یا https باشد.");
            }

            return uri.AbsoluteUri;
        }

        private async Task SaveAsync(CancellationToken cancellationToken)
        {
            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException exception) when (exception.GetBaseException() is SqlException { Number: 2601 or 2627 })
            {
                throw new ConflictException("این فایل قبلاً به این محصول متصل شده است.");
            }
            catch (DbUpdateException exception) when (exception.GetBaseException() is SqlException { Number: 547 })
            {
                throw new ConflictException("فایل انتخاب‌شده هم‌زمان حذف شد. لطفاً دوباره تلاش کنید.");
            }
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

        public async Task<IReadOnlyList<ProductFileDto>> GetAsync(int productId, CancellationToken cancellationToken = default)
        {
            return await _context.ProductFiles
                .AsNoTracking()
                .Where(f => f.ProductId == productId)
                .OrderBy(f => f.Id)
                .Select(f => new ProductFileDto
                {
                    Id = f.Id,
                    Title = f.Title,
                    FileId = f.FileAssetId,
                    FileName = f.FileAsset != null ? f.FileAsset.OriginalFileName : null,
                    Size = f.FileAsset != null ? (long?)f.FileAsset.Size : null,
                    ExternalUrl = f.ExternalUrl,
                    CreatedAt = f.CreatedAt
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<ProductFileDto> AttachAsync(int productId, AttachProductFileDto dto, CancellationToken cancellationToken = default)
        {
            var title = dto.Title?.Trim();

            if (title != null && title.Length > MaxTitleLength)
            {
                throw new ArgumentException($"عنوان فایل نباید بیشتر از {MaxTitleLength} کاراکتر باشد.");
            }

            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            await _context.LockProductAsync(productId, cancellationToken);

            await FileLockHelper.EnsureAvailableAsync(_context, dto.FileId, cancellationToken);

            await EnsureDownloadableAsync(productId, cancellationToken);

            if (await _context.ProductFiles.AnyAsync(f => f.ProductId == productId && f.FileAssetId == dto.FileId, cancellationToken))
            {
                throw new ConflictException("این فایل قبلاً به این محصول متصل شده است.");
            }

            var asset = await _context.FileAssets.AsNoTracking().FirstAsync(f => f.Id == dto.FileId, cancellationToken);

            var file = new ProductFile
            {
                ProductId = productId,
                FileAssetId = asset.Id,
                Title = string.IsNullOrEmpty(title) ? asset.Title : title,
                CreatedAt = DateTime.UtcNow
            };

            _context.ProductFiles.Add(file);

            await SaveAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return ToDto(file, asset);
        }

        public async Task<ProductFileDto> AddLinkAsync(int productId, AddProductLinkDto dto, CancellationToken cancellationToken = default)
        {
            var url = ParseUrl(dto.Url);

            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            await _context.LockProductAsync(productId, cancellationToken);

            await EnsureDownloadableAsync(productId, cancellationToken);

            var file = new ProductFile
            {
                ProductId = productId,
                Title = dto.Title.Trim(),
                ExternalUrl = url,
                CreatedAt = DateTime.UtcNow
            };

            _context.ProductFiles.Add(file);

            await SaveAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return ToDto(file, null);
        }

        public async Task<ProductFileDto> UpdateAsync(int productId, int fileId, UpdateProductFileDto dto, CancellationToken cancellationToken = default)
        {
            var title = dto.Title?.Trim();

            if (title != null && title.Length == 0)
            {
                throw new ArgumentException("عنوان فایل نمی‌تواند خالی باشد.");
            }

            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            await _context.LockProductAsync(productId, cancellationToken);

            var file = await _context.ProductFiles
                .Include(f => f.FileAsset)
                .FirstOrDefaultAsync(f => f.Id == fileId && f.ProductId == productId, cancellationToken)
                ?? throw new NotFoundException("فایل مورد نظر یافت نشد.");

            if (title != null)
            {
                file.Title = title;
            }

            if (dto.Url != null)
            {
                if (file.ExternalUrl == null)
                {
                    throw new ConflictException("نشانی فقط برای فایل‌های لینکی قابل تغییر است.");
                }

                file.ExternalUrl = ParseUrl(dto.Url);
            }

            await SaveAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return ToDto(file, file.FileAsset);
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
                throw new ConflictException("این محصول فروخته شده و آخرین فایل آن قابل جدا شدن نیست. ابتدا فایل جایگزین را اضافه کنید.");
            }

            await _context.DownloadRecords.Where(r => r.ProductFileId == fileId).ExecuteDeleteAsync(cancellationToken);

            _context.ProductFiles.Remove(file);

            await SaveAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);
        }
    }
}
