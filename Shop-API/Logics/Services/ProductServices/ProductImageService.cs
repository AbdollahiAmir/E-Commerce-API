using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Shop_API.DTOs.ProductDTOs;
using Shop_API.Data;
using Shop_API.Exceptions;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.MediaHelpers;
using Shop_API.Logics.Helpers.ProductHelpers;
using Shop_API.Logics.IServices.IMediaServices;
using Shop_API.Logics.IServices.IProductServices;
using Shop_API.Models.ProductModels;

namespace Shop_API.Logics.Services.ProductServices
{
    public class ProductImageService : IProductImageService
    {
        private const int MaxImagesPerProduct = 10;
        private const string MediaDeletedMessage = "تصویر انتخاب‌شده هم‌زمان حذف شد. لطفاً تصویر دیگری انتخاب کنید.";

        private readonly AppDbContext _context;
        private readonly IMediaService _mediaService;

        public ProductImageService(AppDbContext context, IMediaService mediaService)
        {
            _context = context;
            _mediaService = mediaService;
        }

        private static string? NormalizeAltText(string? altText)
        {
            var value = altText?.Trim();
            return string.IsNullOrEmpty(value) ? null : value;
        }

        private static int ValidateDisplayOrder(int displayOrder)
        {
            if (displayOrder < 0)
                throw new ArgumentException("ترتیب نمایش نمی‌تواند منفی باشد.");

            return displayOrder;
        }

        private static ProductImageDto Map(ProductImage image)
        {
            return new ProductImageDto
            {
                Id = image.Id,
                RowVersion = image.RowVersion,
                ProductId = image.ProductId,
                MediaId = image.MediaId,
                AltText = image.AltText,
                DisplayOrder = image.DisplayOrder,
                IsMain = image.IsMain,
                CreatedAt = image.CreatedAt
            };
        }

        private async Task SaveAsync(CancellationToken cancellationToken)
        {
            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new ConflictException("این تصویر هم‌زمان توسط عملیات دیگری تغییر کرده است. لطفاً دوباره تلاش کنید.");
            }
            catch (DbUpdateException exception) when (exception.GetBaseException() is SqlException { Number: 2601 or 2627 })
            {
                throw new ConflictException("این تصویر قبلاً ثبت شده است یا تصویر اصلی هم‌زمان تغییر کرد. لطفاً دوباره تلاش کنید.");
            }
            catch (DbUpdateException exception) when (exception.GetBaseException() is SqlException { Number: 547 })
            {
                throw new ConflictException(MediaDeletedMessage);
            }
        }

        private async Task LockProductAsync(int productId, CancellationToken cancellationToken)
        {
            var locked = await _context.Database
                .SqlQuery<int>($"SELECT [Id] AS [Value] FROM [Products] WITH (UPDLOCK, ROWLOCK) WHERE [Id] = {productId}")
                .ToListAsync(cancellationToken);

            if (locked.Count == 0)
                throw new NotFoundException("محصول مورد نظر یافت نشد.");
        }

        private Task DemoteOtherMainImagesAsync(int productId, int? exceptImageId, CancellationToken cancellationToken)
        {
            return _context.ProductImages
                .Where(i => i.ProductId == productId && i.IsMain && (exceptImageId == null || i.Id != exceptImageId))
                .ExecuteUpdateAsync(setters => setters.SetProperty(i => i.IsMain, false), cancellationToken);
        }

        private async Task<ProductImage> GetImageAsync(int productId, int imageId, CancellationToken cancellationToken)
        {
            return await _context.ProductImages
                .FirstOrDefaultAsync(i => i.Id == imageId && i.ProductId == productId, cancellationToken)
                ?? throw new NotFoundException("تصویر مورد نظر برای این محصول یافت نشد.");
        }

        public async Task<ProductImageDto> AddAsync(int productId, AddProductImageDto dto, CancellationToken cancellationToken = default)
        {
            var displayOrder = dto.DisplayOrder.HasValue
                ? ValidateDisplayOrder(dto.DisplayOrder.Value)
                : (int?)null;

            await using var transaction =
                await _context.Database.BeginTransactionAsync(cancellationToken);

            await LockProductAsync(productId, cancellationToken);

            await MediaLockHelper.EnsureAvailableAsync(
                _context,
                dto.MediaId,
                cancellationToken);

            var existing = await _context.ProductImages
                .AsNoTracking()
                .Where(i => i.ProductId == productId)
                .Select(i => new { i.MediaId, i.DisplayOrder })
                .ToListAsync(cancellationToken);

            var count = existing.Count;

            if (count >= MaxImagesPerProduct)
                throw new ConflictException($"هر محصول حداکثر می‌تواند {MaxImagesPerProduct} تصویر داشته باشد.");

            if (existing.Any(i => i.MediaId == dto.MediaId))
                throw new ConflictException("این تصویر قبلاً برای این محصول ثبت شده است.");

            var isMain = dto.IsMain || count == 0;

            if (isMain && count > 0)
                await DemoteOtherMainImagesAsync(productId, null, cancellationToken);

            displayOrder ??= count == 0 ? 0 : existing.Max(i => i.DisplayOrder) + 1;

            var image = new ProductImage
            {
                ProductId = productId,
                MediaId = dto.MediaId,
                AltText = NormalizeAltText(dto.AltText),
                DisplayOrder = displayOrder.Value,
                IsMain = isMain,
                CreatedAt = DateTime.UtcNow
            };

            _context.ProductImages.Add(image);

            await SaveAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return Map(image);
        }

        public async Task<IReadOnlyList<ProductImageDto>> GetAllAsync(int productId, CancellationToken cancellationToken = default)
        {
            var productExists = await _context.Products
                .AnyAsync(p => p.Id == productId, cancellationToken);

            if (!productExists)
                throw new NotFoundException("محصول مورد نظر یافت نشد.");

            return await _context.ProductImages
                .AsNoTracking()
                .Where(i => i.ProductId == productId)
                .OrderBy(i => i.DisplayOrder)
                .ThenBy(i => i.Id)
                .Select(i => new ProductImageDto
                {
                    Id = i.Id,
                    RowVersion = i.RowVersion,
                    ProductId = i.ProductId,
                    MediaId = i.MediaId,
                    AltText = i.AltText,
                    DisplayOrder = i.DisplayOrder,
                    IsMain = i.IsMain,
                    CreatedAt = i.CreatedAt
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<ProductImageDto> EditAsync(int productId, int imageId, EditProductImageDto dto, CancellationToken cancellationToken = default)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(cancellationToken);

            await LockProductAsync(productId, cancellationToken);

            var image = await GetImageAsync(productId, imageId, cancellationToken);

            RowVersionGuard.EnsureCurrent(image.RowVersion, dto.RowVersion);

            var changed = false;

            if (dto.AltText != null)
            {
                var altText = NormalizeAltText(dto.AltText);

                if (altText != image.AltText)
                {
                    image.AltText = altText;
                    changed = true;
                }
            }

            if (dto.DisplayOrder.HasValue)
            {
                var displayOrder = ValidateDisplayOrder(dto.DisplayOrder.Value);

                if (displayOrder != image.DisplayOrder)
                {
                    image.DisplayOrder = displayOrder;
                    changed = true;
                }
            }

            if (dto.IsMain.HasValue)
            {
                if (!dto.IsMain.Value && image.IsMain)
                    throw new ArgumentException("برای تغییر تصویر اصلی، یکی از تصاویر دیگر را به‌عنوان تصویر اصلی انتخاب کنید.");

                if (dto.IsMain.Value && !image.IsMain)
                {
                    await DemoteOtherMainImagesAsync(productId, image.Id, cancellationToken);
                    image.IsMain = true;
                    changed = true;
                }
            }

            if (changed)
            {
                await SaveAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }

            return Map(image);
        }

        public async Task DeleteAsync(int productId, int imageId, CancellationToken cancellationToken = default)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(cancellationToken);

            await LockProductAsync(productId, cancellationToken);

            var image = await GetImageAsync(productId, imageId, cancellationToken);
            var wasMain = image.IsMain;
            var mediaId = image.MediaId;

            _context.ProductImages.Remove(image);

            await SaveAsync(cancellationToken);

            if (wasMain)
            {
                var nextId = await _context.ProductImages
                    .Where(i => i.ProductId == productId)
                    .OrderBy(i => i.DisplayOrder)
                    .ThenBy(i => i.Id)
                    .Select(i => (int?)i.Id)
                    .FirstOrDefaultAsync(cancellationToken);

                if (nextId.HasValue)
                {
                    await _context.ProductImages
                        .Where(i => i.Id == nextId.Value)
                        .ExecuteUpdateAsync(
                            setters => setters.SetProperty(i => i.IsMain, true),
                            cancellationToken);
                }
            }

            await transaction.CommitAsync(cancellationToken);

            await _mediaService.DeleteIfUnusedAsync([mediaId]);
        }
    }
}
