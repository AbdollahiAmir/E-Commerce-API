
using Microsoft.EntityFrameworkCore;
using Shop_API.Data;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.Exceptions;
using Shop_API.Logics.Helpers;
using Shop_API.Logics.IServices.IMediaServices;
using Shop_API.Models.MediaModels;
using System.Globalization;

namespace Shop_API.Logics.Services.MediaServices
{
    public class MediaService : IMediaService
    {
        private const int MaxFileNameLength = 255;
        private const int MaxPageSize = 100;
        private const int RecoveryBatchSize = 50;
        private const string InUseMessage = "این تصویر در حال استفاده است و قابل حذف نیست.";
        private const string ConcurrencyMessage = "این تصویر هم‌زمان توسط عملیات دیگری تغییر کرده است. لطفاً دوباره تلاش کنید.";

        private readonly AppDbContext _context;
        private readonly IImageService _imageService;
        private readonly ILogger<MediaService> _logger;

        public MediaService(
            AppDbContext context,
            IImageService imageService,
            ILogger<MediaService> logger)
        {
            _context = context;
            _imageService = imageService;
            _logger = logger;
        }

        private static string GetSafeFileName(string? fileName)
        {
            var name = (fileName ?? string.Empty).Replace('\\', '/');
            name = name[(name.LastIndexOf('/') + 1)..].Trim();

            if (name.Length == 0)
                name = "image";

            if (name.Length > MaxFileNameLength)
                name = name[..MaxFileNameLength];

            return name;
        }

        private Task<bool> IsUsedAsync(Guid id, CancellationToken cancellationToken)
        {
            return _context.Media.AnyAsync(
                m => m.Id == id &&
                (m.BrandLogos.Any() ||
                 m.CategoryImages.Any() ||
                 m.ProductVariantImages.Any() ||
                 m.ProductImages.Any()),
                cancellationToken);
        }

        private async Task SaveAsync(CancellationToken cancellationToken)
        {
            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new ConflictException(ConcurrencyMessage);
            }
        }

        private async Task<string?> MarkForDeletionAsync(
            Guid id,
            CancellationToken cancellationToken)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(cancellationToken);

            var locked = await MediaLockHelper.LockAsync(
                _context,
                id,
                cancellationToken);

            if (!locked)
            {
                await transaction.CommitAsync(cancellationToken);
                return null;
            }

            var media = await _context.Media
                .FirstOrDefaultAsync(m => m.Id == id, cancellationToken);

            if (media == null)
            {
                await transaction.CommitAsync(cancellationToken);
                return null;
            }

            if (await IsUsedAsync(id, cancellationToken))
                throw new ConflictException(InUseMessage);

            if (!media.IsDeleting)
            {
                media.IsDeleting = true;
                media.DeletionRequestedAt = DateTime.UtcNow;

                await SaveAsync(cancellationToken);
            }

            var storageKey = media.StorageKey;

            await transaction.CommitAsync(cancellationToken);

            return storageKey;
        }

        private async Task<bool> ProcessPendingDeletionAsync(
            Guid id,
            CancellationToken cancellationToken)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(cancellationToken);

            var locked = await MediaLockHelper.LockAsync(
                _context,
                id,
                cancellationToken);

            if (!locked)
            {
                await transaction.CommitAsync(cancellationToken);
                return false;
            }

            var media = await _context.Media
                .FirstOrDefaultAsync(m => m.Id == id, cancellationToken);

            if (media == null || !media.IsDeleting)
            {
                await transaction.CommitAsync(cancellationToken);
                return false;
            }

            if (await IsUsedAsync(id, cancellationToken))
                throw new ConflictException(InUseMessage);

            await _imageService.DeleteAsync(
                media.StorageKey,
                cancellationToken);

            await _context.Media
                .Where(m => m.Id == id && m.IsDeleting)
                .ExecuteDeleteAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return true;
        }

        private async Task DeleteUnusedMediaAsync(
            Guid id,
            CancellationToken cancellationToken)
        {
            var storageKey = await MarkForDeletionAsync(id, cancellationToken);

            if (storageKey == null)
                return;

            await ProcessPendingDeletionAsync(id, cancellationToken);
        }

        public async Task<MediaUploadDto> UploadAsync(
            IFormFile image,
            CancellationToken cancellationToken = default)
        {
            if (image == null || image.Length == 0)
                throw new ArgumentException("لطفاً یک تصویر انتخاب کنید.");

            var now = DateTime.UtcNow;

            var storageFolder = string.Create(
                CultureInfo.InvariantCulture,
                $"media/{now.Year}/{now.Month:00}");

            var saved = await _imageService.SaveAsync(
                image,
                storageFolder,
                cancellationToken);

            var media = new Media
            {
                StorageKey = saved.StorageKey,
                OriginalFileName = GetSafeFileName(image.FileName),
                ContentType = saved.ContentType,
                Size = saved.Size,
                Width = saved.Width,
                Height = saved.Height,
                CreatedAt = now
            };

            try
            {
                _context.Media.Add(media);
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (Exception exception)
            {
                try
                {
                    await _imageService.DeleteAsync(
                        saved.StorageKey,
                        CancellationToken.None);
                }
                catch (Exception cleanupException)
                {
                    _logger.LogError(
                        cleanupException,
                        "پاک‌سازی فایل {StorageKey} پس از ناموفق بودن ثبت رسانه در پایگاه داده انجام نشد.",
                        saved.StorageKey);
                }

                _logger.LogError(
                    exception,
                    "ثبت اطلاعات رسانه در پایگاه داده با خطا مواجه شد.");

                throw;
            }

            return new MediaUploadDto
            {
                Id = media.Id,
                OriginalFileName = media.OriginalFileName,
                ContentType = media.ContentType,
                Size = media.Size,
                Width = saved.Width,
                Height = saved.Height,
                CreatedAt = media.CreatedAt
            };
        }

        public async Task<PagedResult<MediaListDto>> GetPagedAsync(
            int page,
            int pageSize,
            string? search,
            CancellationToken cancellationToken = default)
        {
            if (page < 1)
                throw new ArgumentException("شماره صفحه باید بزرگ‌تر یا مساوی ۱ باشد.");

            if (pageSize < 1 || pageSize > MaxPageSize)
                throw new ArgumentException($"تعداد آیتم‌های هر صفحه باید بین ۱ تا {MaxPageSize} باشد.");

            var skip = (long)(page - 1) * pageSize;

            if (skip > int.MaxValue)
                throw new ArgumentException("شماره صفحه معتبر نیست.");

            var query = _context.Media
                .AsNoTracking()
                .Where(m => !m.IsDeleting);

            var term = search?.Trim();

            if (!string.IsNullOrEmpty(term))
                query = query.Where(m => m.OriginalFileName.Contains(term));

            var totalCount = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderByDescending(m => m.CreatedAt)
                .ThenByDescending(m => m.Id)
                .Skip((int)skip)
                .Take(pageSize)
                .Select(m => new MediaListDto
                {
                    Id = m.Id,
                    OriginalFileName = m.OriginalFileName,
                    Size = m.Size,
                    Width = m.Width,
                    Height = m.Height,
                    CreatedAt = m.CreatedAt,
                    IsUsed = m.BrandLogos.Any() ||
                             m.CategoryImages.Any() ||
                             m.ProductVariantImages.Any() ||
                             m.ProductImages.Any()
                })
                .ToListAsync(cancellationToken);

            return new PagedResult<MediaListDto>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        public Task<MediaUploadDto?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            return _context.Media
                .AsNoTracking()
                .Where(m => m.Id == id && !m.IsDeleting)
                .Select(m => new MediaUploadDto
                {
                    Id = m.Id,
                    OriginalFileName = m.OriginalFileName,
                    ContentType = m.ContentType,
                    Size = m.Size,
                    Width = m.Width ?? 0,
                    Height = m.Height ?? 0,
                    CreatedAt = m.CreatedAt
                })
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<(Stream Stream, string ContentType)?> OpenAsync(
            Guid id,
            bool thumbnail = false,
            CancellationToken cancellationToken = default)
        {
            var storageKey = await _context.Media
                .AsNoTracking()
                .Where(m => m.Id == id && !m.IsDeleting)
                .Select(m => m.StorageKey)
                .FirstOrDefaultAsync(cancellationToken);

            if (storageKey == null)
                return null;

            return await _imageService.OpenAsync(
                storageKey,
                thumbnail,
                cancellationToken);
        }

        public async Task DeleteAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            var mediaExists = await _context.Media
                .AnyAsync(m => m.Id == id, cancellationToken);

            if (!mediaExists)
                throw new NotFoundException("تصویر مورد نظر یافت نشد.");

            await DeleteUnusedMediaAsync(id, cancellationToken);
        }

        public async Task DeleteIfUnusedAsync(IEnumerable<Guid> mediaIds)
        {
            foreach (var id in mediaIds.Distinct())
            {
                try
                {
                    await DeleteUnusedMediaAsync(id, CancellationToken.None);
                }
                catch (NotFoundException)
                {
                }
                catch (ConflictException exception)
                {
                    _logger.LogWarning(
                        exception,
                        "حذف رسانه {MediaId} انجام نشد.",
                        id);
                }
                catch (Exception exception)
                {
                    _logger.LogError(
                        exception,
                        "پاک‌سازی رسانه {MediaId} با خطا مواجه شد.",
                        id);
                }
            }
        }

        public async Task<int> RecoverPendingDeletionsAsync(
            CancellationToken cancellationToken = default)
        {
            var ids = await _context.Media
                .AsNoTracking()
                .Where(m => m.IsDeleting)
                .OrderBy(m => m.DeletionRequestedAt)
                .Select(m => m.Id)
                .Take(RecoveryBatchSize)
                .ToListAsync(cancellationToken);

            var recovered = 0;

            foreach (var id in ids)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    if (await ProcessPendingDeletionAsync(id, cancellationToken))
                        recovered++;
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    _logger.LogError(
                        exception,
                        "بازیابی حذف رسانه {MediaId} ناموفق بود. این رسانه در اجرای بعدی دوباره بررسی می‌شود.",
                        id);
                }
            }

            return recovered;
        }
    }
}
