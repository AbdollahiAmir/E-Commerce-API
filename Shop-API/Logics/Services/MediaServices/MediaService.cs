using Microsoft.EntityFrameworkCore;
using Shop_API.Data;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.Exceptions;
using Shop_API.Logics.Helpers.MediaHelpers;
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

        private static readonly TimeSpan UploadLeaseTimeout =
            TimeSpan.FromHours(2);

        private const string InUseMessage =
            "این تصویر در حال استفاده است و قابل حذف نیست.";

        private const string ConcurrencyMessage =
            "این تصویر هم‌زمان توسط عملیات دیگری تغییر کرده است. لطفاً دوباره تلاش کنید.";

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

        private async Task<bool> IsUsedAsync(
            Guid id,
            CancellationToken cancellationToken)
        {
            var referencedByMediaRelation = await _context.Media.AnyAsync(
                m => m.Id == id &&
                (
                    m.BrandLogos.Any() ||
                    m.CategoryImages.Any() ||
                    m.ProductVariantImages.Any() ||
                    m.ProductImages.Any() ||
                    m.BlogCovers.Any() ||
                    m.BlogPostImages.Any() ||
                    m.SiteLogos.Any() ||
                    m.SiteFavicons.Any()
                ),
                cancellationToken);

            if (referencedByMediaRelation) return true;

            var mediaId = id.ToString();
            return await _context.Pages.AnyAsync(
                p => p.OgImageMediaId == id || (p.Content != null && p.Content.Contains(mediaId)),
                cancellationToken);
        }

        private async Task SaveAsync(
            CancellationToken cancellationToken)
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
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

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
                .FirstOrDefaultAsync(
                    m => m.Id == id,
                    cancellationToken);

            if (media == null)
            {
                await transaction.CommitAsync(cancellationToken);
                return null;
            }

            if (media.IsUploading)
            {
                throw new ConflictException(
                    "این تصویر هنوز در حال آپلود است.");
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
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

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
                .FirstOrDefaultAsync(
                    m => m.Id == id,
                    cancellationToken);

            if (media == null ||
                !media.IsDeleting ||
                media.IsUploading)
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
            var storageKey = await MarkForDeletionAsync(
                id,
                cancellationToken);

            if (storageKey == null)
                return;

            await ProcessPendingDeletionAsync(
                id,
                cancellationToken);
        }

        private async Task CleanupFailedUploadAsync(
            Guid id,
            CancellationToken cancellationToken)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            var locked = await MediaLockHelper.LockAsync(
                _context,
                id,
                cancellationToken);

            if (!locked)
            {
                await transaction.CommitAsync(cancellationToken);
                return;
            }

            // مقدار واقعی دیتابیس لازم است، نه نمونه‌ی تغییرکرده‌ی داخل ChangeTracker
            var media = await _context.Media
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    m => m.Id == id,
                    cancellationToken);

            if (media == null || !media.IsUploading)
            {
                await transaction.CommitAsync(cancellationToken);
                return;
            }

            await _imageService.DeleteAsync(
                media.StorageKey,
                cancellationToken);

            await _context.Media
                .Where(m => m.Id == id && m.IsUploading)
                .ExecuteDeleteAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);
        }

        private async Task<bool> ProcessPendingUploadAsync(
            Guid id,
            DateTime cutoff,
            CancellationToken cancellationToken)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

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
                .FirstOrDefaultAsync(
                    m => m.Id == id,
                    cancellationToken);

            if (media == null ||
                !media.IsUploading ||
                media.UploadStartedAt == null ||
                media.UploadStartedAt >= cutoff)
            {
                await transaction.CommitAsync(cancellationToken);
                return false;
            }

            await _imageService.DeleteAsync(
                media.StorageKey,
                cancellationToken);

            await _context.Media
                .Where(m =>
                    m.Id == id &&
                    m.IsUploading &&
                    m.UploadStartedAt < cutoff)
                .ExecuteDeleteAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return true;
        }

        public async Task<MediaUploadDto> UploadAsync(
            IFormFile image,
            CancellationToken cancellationToken = default)
        {
            if (image == null || image.Length == 0)
                throw new ArgumentException("لطفاً یک تصویر انتخاب کنید.");

            var now = DateTime.UtcNow;

            var mediaId = Guid.NewGuid();

            var storageFolder = string.Create(
                CultureInfo.InvariantCulture,
                $"media/{now.Year}/{now.Month:00}");

            var storageKey = $"{storageFolder}/{mediaId:N}.webp";

            // ابتدا رزرو رکورد در دیتابیس
            var media = new Media
            {
                Id = mediaId,
                StorageKey = storageKey,
                OriginalFileName = GetSafeFileName(image.FileName),
                ContentType = "application/octet-stream",
                Size = 1,
                CreatedAt = now,
                IsUploading = true,
                UploadStartedAt = now
            };

            _context.Media.Add(media);

            await _context.SaveChangesAsync(cancellationToken);

            try
            {
                // ذخیره فایل با نام قطعی مبتنی بر MediaId
                var saved = await _imageService.SaveAsync(
                    image,
                    storageFolder,
                    mediaId,
                    cancellationToken);

                // فعال‌سازی رکورد بعد از ذخیره کامل فایل
                await using var transaction =
                    await _context.Database.BeginTransactionAsync(
                        cancellationToken);

                var locked = await MediaLockHelper.LockAsync(
                    _context,
                    mediaId,
                    cancellationToken);

                if (!locked)
                {
                    throw new InvalidOperationException(
                        "رکورد رزرو آپلود پیدا نشد.");
                }

                var currentMedia = await _context.Media
                    .FirstOrDefaultAsync(
                        m => m.Id == mediaId,
                        cancellationToken);

                if (currentMedia == null || !currentMedia.IsUploading)
                {
                    throw new InvalidOperationException(
                        "وضعیت آپلود رسانه معتبر نیست.");
                }

                currentMedia.StorageKey = saved.StorageKey;
                currentMedia.ContentType = saved.ContentType;
                currentMedia.Size = saved.Size;
                currentMedia.Width = saved.Width;
                currentMedia.Height = saved.Height;

                currentMedia.IsUploading = false;
                currentMedia.UploadStartedAt = null;

                await SaveAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                return new MediaUploadDto
                {
                    Id = currentMedia.Id,
                    OriginalFileName = currentMedia.OriginalFileName,
                    ContentType = currentMedia.ContentType,
                    Size = currentMedia.Size,
                    Width = currentMedia.Width ?? 0,
                    Height = currentMedia.Height ?? 0,
                    CreatedAt = currentMedia.CreatedAt
                };
            }
            catch (Exception exception)
            {
                try
                {
                    await CleanupFailedUploadAsync(
                        mediaId,
                        CancellationToken.None);
                }
                catch (Exception cleanupException)
                {
                    _logger.LogError(
                        cleanupException,
                        "پاک‌سازی آپلود ناموفق رسانه {MediaId} انجام نشد. سرویس بازیابی بعداً آن را بررسی می‌کند.",
                        mediaId);
                }

                // خطای ورودی کاربر یا لغو درخواست، خطای سرور نیست
                var level = exception switch
                {
                    ArgumentException => LogLevel.Warning,
                    OperationCanceledException when cancellationToken.IsCancellationRequested => LogLevel.Information,
                    _ => LogLevel.Error
                };

                _logger.Log(
                    level,
                    exception,
                    "آپلود رسانه {MediaId} ناموفق بود.",
                    mediaId);

                throw;
            }
        }

        public async Task<PagedResult<MediaListDto>> GetPagedAsync(
            int page,
            int pageSize,
            string? search,
            CancellationToken cancellationToken = default)
        {
            if (page < 1)
                throw new ArgumentException(
                    "شماره صفحه باید بزرگ‌تر یا مساوی ۱ باشد.");

            if (pageSize < 1 || pageSize > MaxPageSize)
                throw new ArgumentException(
                    $"تعداد آیتم‌های هر صفحه باید بین ۱ تا {MaxPageSize} باشد.");

            var skip = (long)(page - 1) * pageSize;

            if (skip > int.MaxValue)
                throw new ArgumentException("شماره صفحه معتبر نیست.");

            var query = _context.Media
                .AsNoTracking()
                .Where(m => !m.IsDeleting && !m.IsUploading);

            var term = search?.Trim();

            if (!string.IsNullOrEmpty(term))
                query = query.Where(
                    m => m.OriginalFileName.Contains(term));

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
                    IsUsed =
                        m.BrandLogos.Any() ||
                        m.CategoryImages.Any() ||
                        m.ProductVariantImages.Any() ||
                        m.ProductImages.Any() ||
                        m.BlogCovers.Any() ||
                        m.BlogPostImages.Any() || m.PageImages.Any() || m.StaticPageSlots.Any() ||
                        m.SiteLogos.Any() ||
                        m.SiteFavicons.Any()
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
                .Where(m =>
                    m.Id == id &&
                    !m.IsDeleting &&
                    !m.IsUploading)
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
                .Where(m =>
                    m.Id == id &&
                    !m.IsDeleting &&
                    !m.IsUploading)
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
                throw new NotFoundException(
                    "تصویر مورد نظر یافت نشد.");

            await DeleteUnusedMediaAsync(
                id,
                cancellationToken);
        }

        public async Task DeleteIfUnusedAsync(
            IEnumerable<Guid> mediaIds)
        {
            foreach (var id in mediaIds.Distinct())
            {
                try
                {
                    // تصویر مشترک که هنوز استفاده می‌شود، حالت عادی است
                    if (await IsUsedAsync(id, CancellationToken.None))
                        continue;

                    await DeleteUnusedMediaAsync(
                        id,
                        CancellationToken.None);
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

        public async Task<int> CleanupUnusedAsync(
            TimeSpan olderThan,
            CancellationToken cancellationToken = default)
        {
            var cutoff = DateTime.UtcNow - olderThan;

            var ids = await _context.Media
                .AsNoTracking()
                .Where(m =>
                    !m.IsUploading &&
                    !m.IsDeleting &&
                    m.CreatedAt < cutoff &&
                    !m.BrandLogos.Any() &&
                    !m.CategoryImages.Any() &&
                    !m.ProductVariantImages.Any() &&
                    !m.ProductImages.Any() &&
                    !m.BlogCovers.Any() &&
                    !m.BlogPostImages.Any() && !m.PageImages.Any() && !m.StaticPageSlots.Any() &&
                    !m.SiteLogos.Any() &&
                    !m.SiteFavicons.Any())
                .OrderBy(m => m.CreatedAt)
                .Select(m => m.Id)
                .Take(RecoveryBatchSize)
                .ToListAsync(cancellationToken);

            if (ids.Count > 0)
            {
                await DeleteIfUnusedAsync(ids);
            }

            return ids.Count;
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
                    if (await ProcessPendingDeletionAsync(
                        id,
                        cancellationToken))
                    {
                        recovered++;
                    }
                }
                catch (OperationCanceledException)
                    when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    _logger.LogError(
                        exception,
                        "بازیابی حذف رسانه {MediaId} ناموفق بود.",
                        id);
                }
            }

            return recovered;
        }

        public async Task<int> RecoverPendingUploadsAsync(
            CancellationToken cancellationToken = default)
        {
            var cutoff = DateTime.UtcNow - UploadLeaseTimeout;

            var ids = await _context.Media
                .AsNoTracking()
                .Where(m =>
                    m.IsUploading &&
                    m.UploadStartedAt != null &&
                    m.UploadStartedAt < cutoff)
                .OrderBy(m => m.UploadStartedAt)
                .Select(m => m.Id)
                .Take(RecoveryBatchSize)
                .ToListAsync(cancellationToken);

            var recovered = 0;

            foreach (var id in ids)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    if (await ProcessPendingUploadAsync(
                        id,
                        cutoff,
                        cancellationToken))
                    {
                        recovered++;
                    }
                }
                catch (OperationCanceledException)
                    when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    _logger.LogError(
                        exception,
                        "بازیابی آپلود ناقص رسانه {MediaId} ناموفق بود.",
                        id);
                }
            }

            return recovered;
        }
    }
}