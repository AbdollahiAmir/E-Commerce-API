using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Shop_API.DTOs.FileDTOs;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.Data;
using Shop_API.Exceptions;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.FileHelpers;
using Shop_API.Logics.Helpers.ProductHelpers;
using Shop_API.Logics.IServices.IDownloadServices;
using Shop_API.Logics.IServices.IFileServices;
using Shop_API.Logics.IServices.IProductServices;
using Shop_API.Models.FileModels;

namespace Shop_API.Logics.Services.FileServices
{
    public class FileService : IFileService
    {
        private const int MaxFileNameLength = 255;
        private const int MaxTitleLength = 200;
        private const int MaxPageSize = 100;
        private const int RecoveryBatchSize = 50;

        private const string InUseMessage = "این فایل به یک یا چند محصول متصل است و قابل حذف نیست. ابتدا آن را از محصولات جدا کنید.";
        private const string ConcurrencyMessage = "این فایل هم‌زمان توسط عملیات دیگری تغییر کرده است. لطفاً دوباره تلاش کنید.";
        private const string NotFoundMessage = "فایل مورد نظر یافت نشد.";

        private static readonly TimeSpan UploadLeaseTimeout = TimeSpan.FromHours(2);

        private static readonly FileExtensionContentTypeProvider ContentTypes = new();

        private readonly AppDbContext _context;
        private readonly IDownloadStorage _storage;
        private readonly ILogger<FileService> _logger;

        public FileService(AppDbContext context, IDownloadStorage storage, ILogger<FileService> logger)
        {
            _context = context;
            _storage = storage;
            _logger = logger;
        }

        private static string GetSafeFileName(string? fileName)
        {
            var name = (fileName ?? string.Empty).Replace('\\', '/');

            name = name[(name.LastIndexOf('/') + 1)..].Trim();

            if (name.Length == 0)
            {
                name = "file";
            }

            if (name.Length > MaxFileNameLength)
            {
                name = name[^MaxFileNameLength..];
            }

            return name;
        }

        private static string ContentTypeOf(string extension)
        {
            return ContentTypes.TryGetContentType("file" + extension, out var type) ? type : "application/octet-stream";
        }

        private static string NormalizeTitle(string? title, string fallbackFileName)
        {
            var value = title?.Trim();

            if (string.IsNullOrEmpty(value))
            {
                value = Path.GetFileNameWithoutExtension(fallbackFileName).Trim();
            }

            if (string.IsNullOrEmpty(value))
            {
                value = fallbackFileName;
            }

            return value.Length > MaxTitleLength ? value[..MaxTitleLength] : value;
        }

        private Task<bool> IsUsedAsync(Guid id, CancellationToken cancellationToken)
        {
            return _context.ProductFiles.AnyAsync(p => p.FileAssetId == id, cancellationToken);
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

        private async Task<bool> MarkForDeletionAsync(Guid id, CancellationToken cancellationToken)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            if (!await FileLockHelper.LockAsync(_context, id, cancellationToken))
            {
                await transaction.CommitAsync(cancellationToken);

                return false;
            }

            var file = await _context.FileAssets.FirstOrDefaultAsync(f => f.Id == id, cancellationToken);

            if (file == null)
            {
                await transaction.CommitAsync(cancellationToken);

                return false;
            }

            if (file.IsUploading)
            {
                throw new ConflictException("این فایل هنوز در حال آپلود است.");
            }

            if (await IsUsedAsync(id, cancellationToken))
            {
                throw new ConflictException(InUseMessage);
            }

            if (!file.IsDeleting)
            {
                file.IsDeleting = true;
                file.DeletionRequestedAt = DateTime.UtcNow;

                await SaveAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);

            return true;
        }

        private async Task<bool> ProcessPendingDeletionAsync(Guid id, CancellationToken cancellationToken)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            if (!await FileLockHelper.LockAsync(_context, id, cancellationToken))
            {
                await transaction.CommitAsync(cancellationToken);

                return false;
            }

            var file = await _context.FileAssets.FirstOrDefaultAsync(f => f.Id == id, cancellationToken);

            if (file == null || !file.IsDeleting || file.IsUploading)
            {
                await transaction.CommitAsync(cancellationToken);

                return false;
            }

            if (await IsUsedAsync(id, cancellationToken))
            {
                throw new ConflictException(InUseMessage);
            }

            _storage.Delete(file.StorageKey);

            await _context.FileAssets
                .Where(f => f.Id == id && f.IsDeleting)
                .ExecuteDeleteAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return true;
        }

        private async Task DeleteUnusedAsync(Guid id, CancellationToken cancellationToken)
        {
            if (!await MarkForDeletionAsync(id, cancellationToken))
            {
                return;
            }

            await ProcessPendingDeletionAsync(id, cancellationToken);
        }

        private async Task CleanupFailedUploadAsync(Guid id, CancellationToken cancellationToken)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            if (!await FileLockHelper.LockAsync(_context, id, cancellationToken))
            {
                await transaction.CommitAsync(cancellationToken);

                return;
            }

            var file = await _context.FileAssets
                .AsNoTracking()
                .FirstOrDefaultAsync(f => f.Id == id, cancellationToken);

            if (file == null || !file.IsUploading)
            {
                await transaction.CommitAsync(cancellationToken);

                return;
            }

            _storage.Delete(file.StorageKey);

            await _context.FileAssets
                .Where(f => f.Id == id && f.IsUploading)
                .ExecuteDeleteAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);
        }

        private async Task<bool> ProcessPendingUploadAsync(Guid id, DateTime cutoff, CancellationToken cancellationToken)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            if (!await FileLockHelper.LockAsync(_context, id, cancellationToken))
            {
                await transaction.CommitAsync(cancellationToken);

                return false;
            }

            var file = await _context.FileAssets.FirstOrDefaultAsync(f => f.Id == id, cancellationToken);

            if (file == null || !file.IsUploading || file.UploadStartedAt == null || file.UploadStartedAt >= cutoff)
            {
                await transaction.CommitAsync(cancellationToken);

                return false;
            }

            _storage.Delete(file.StorageKey);

            await _context.FileAssets
                .Where(f => f.Id == id && f.IsUploading && f.UploadStartedAt < cutoff)
                .ExecuteDeleteAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return true;
        }

        private async Task<FileDto> LoadDtoAsync(Guid id, CancellationToken cancellationToken)
        {
            return await GetByIdAsync(id, cancellationToken) ?? throw new NotFoundException(NotFoundMessage);
        }

        public async Task<FileDto> UploadAsync(FileUploadRequestDto request, CancellationToken cancellationToken = default)
        {
            var upload = request.File;

            var extension = _storage.ValidateUpload(upload);

            var now = DateTime.UtcNow;

            var id = Guid.NewGuid();

            var originalName = GetSafeFileName(upload.FileName);

            var asset = new FileAsset
            {
                Id = id,
                Title = NormalizeTitle(request.Title, originalName),
                OriginalFileName = originalName,
                Extension = extension,
                StorageKey = $"{id:N}{extension}",
                ContentType = ContentTypeOf(extension),
                Size = 1,
                CreatedAt = now,
                IsUploading = true,
                UploadStartedAt = now
            };

            _context.FileAssets.Add(asset);

            await _context.SaveChangesAsync(cancellationToken);

            try
            {
                await _storage.SaveAsync(upload, asset.StorageKey, cancellationToken);

                await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

                if (!await FileLockHelper.LockAsync(_context, id, cancellationToken))
                {
                    throw new InvalidOperationException("رکورد رزرو آپلود پیدا نشد.");
                }

                var current = await _context.FileAssets.FirstOrDefaultAsync(f => f.Id == id, cancellationToken);

                if (current == null || !current.IsUploading)
                {
                    throw new InvalidOperationException("وضعیت آپلود فایل معتبر نیست.");
                }

                current.Size = upload.Length;
                current.IsUploading = false;
                current.UploadStartedAt = null;

                await SaveAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);
            }
            catch (Exception exception)
            {
                try
                {
                    await CleanupFailedUploadAsync(id, CancellationToken.None);
                }
                catch (Exception cleanupException)
                {
                    _logger.LogError(cleanupException, "پاک‌سازی آپلود ناموفق فایل {FileId} انجام نشد. سرویس بازیابی بعداً آن را بررسی می‌کند.", id);
                }

                var level = exception switch
                {
                    ArgumentException => LogLevel.Warning,
                    OperationCanceledException when cancellationToken.IsCancellationRequested => LogLevel.Information,
                    _ => LogLevel.Error
                };

                _logger.Log(level, exception, "آپلود فایل {FileId} ناموفق بود.", id);

                throw;
            }

            return await LoadDtoAsync(id, cancellationToken);
        }

        public async Task<PagedResult<FileListDto>> GetPagedAsync(int page, int pageSize, string? search, string? extension, bool? unused, CancellationToken cancellationToken = default)
        {
            var skip = ShopHelpers.ToSkip(page, pageSize);

            var query = _context.FileAssets
                .AsNoTracking()
                .Where(f => !f.IsDeleting && !f.IsUploading);

            var term = search?.Trim();

            if (!string.IsNullOrEmpty(term))
            {
                query = query.Where(f => f.Title.Contains(term) || f.OriginalFileName.Contains(term));
            }

            var ext = extension?.Trim().TrimStart('.').ToLowerInvariant();

            if (!string.IsNullOrEmpty(ext))
            {
                var value = "." + ext;

                query = query.Where(f => f.Extension == value);
            }

            if (unused == true)
            {
                query = query.Where(f => !f.ProductFiles.Any());
            }
            else if (unused == false)
            {
                query = query.Where(f => f.ProductFiles.Any());
            }

            var totalCount = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderByDescending(f => f.CreatedAt)
                .ThenByDescending(f => f.Id)
                .Skip(skip)
                .Take(pageSize)
                .Select(f => new FileListDto
                {
                    Id = f.Id,
                    Title = f.Title,
                    OriginalFileName = f.OriginalFileName,
                    Extension = f.Extension,
                    Size = f.Size,
                    CreatedAt = f.CreatedAt,
                    IsUsed = f.ProductFiles.Any(),
                    UsageCount = f.ProductFiles.Count()
                })
                .ToListAsync(cancellationToken);

            return new PagedResult<FileListDto>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        public async Task<FileDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var file = await _context.FileAssets
                .AsNoTracking()
                .Where(f => f.Id == id && !f.IsDeleting && !f.IsUploading)
                .Select(f => new FileDto
                {
                    Id = f.Id,
                    RowVersion = f.RowVersion,
                    Title = f.Title,
                    OriginalFileName = f.OriginalFileName,
                    Extension = f.Extension,
                    ContentType = f.ContentType,
                    Size = f.Size,
                    CreatedAt = f.CreatedAt,
                    UpdatedAt = f.UpdatedAt
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (file == null)
            {
                return null;
            }

            file.Usages = await _context.ProductFiles
                .AsNoTracking()
                .Where(p => p.FileAssetId == id)
                .OrderBy(p => p.Product.Name)
                .ThenBy(p => p.Id)
                .Select(p => new FileUsageDto
                {
                    ProductFileId = p.Id,
                    ProductId = p.ProductId,
                    ProductName = p.Product.Name
                })
                .ToListAsync(cancellationToken);

            return file;
        }

        public async Task<FileDto> UpdateAsync(Guid id, UpdateFileDto dto, CancellationToken cancellationToken = default)
        {
            var title = dto.Title.Trim();

            if (title.Length == 0 || title.Length > MaxTitleLength)
            {
                throw new ArgumentException($"عنوان فایل باید بین ۱ تا {MaxTitleLength} کاراکتر باشد.");
            }

            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            if (!await FileLockHelper.LockAsync(_context, id, cancellationToken))
            {
                throw new NotFoundException(NotFoundMessage);
            }

            var file = await _context.FileAssets.FirstOrDefaultAsync(f => f.Id == id && !f.IsDeleting && !f.IsUploading, cancellationToken)
                ?? throw new NotFoundException(NotFoundMessage);

            RowVersionGuard.EnsureCurrent(file.RowVersion, dto.RowVersion);

            if (title != file.Title)
            {
                file.Title = title;
                file.UpdatedAt = DateTime.UtcNow;

                await SaveAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);

            return await LoadDtoAsync(id, cancellationToken);
        }

        public async Task<(Stream Stream, string FileName, string ContentType)?> OpenAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var file = await _context.FileAssets
                .AsNoTracking()
                .Where(f => f.Id == id && !f.IsDeleting && !f.IsUploading)
                .Select(f => new { f.StorageKey, f.OriginalFileName, f.ContentType })
                .FirstOrDefaultAsync(cancellationToken);

            if (file == null)
            {
                return null;
            }

            var stream = _storage.OpenRead(file.StorageKey);

            return stream == null ? null : (stream, file.OriginalFileName, file.ContentType);
        }

        public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        {
            if (!await _context.FileAssets.AnyAsync(f => f.Id == id, cancellationToken))
            {
                throw new NotFoundException(NotFoundMessage);
            }

            await DeleteUnusedAsync(id, cancellationToken);
        }

        public FileSettingsDto GetSettings()
        {
            return new FileSettingsDto
            {
                MaxUploadBytes = _storage.MaxUploadBytes,
                AllowedExtensions = _storage.AllowedExtensions
            };
        }

        public async Task<int> RecoverPendingDeletionsAsync(CancellationToken cancellationToken = default)
        {
            var ids = await _context.FileAssets
                .AsNoTracking()
                .Where(f => f.IsDeleting)
                .OrderBy(f => f.DeletionRequestedAt)
                .Select(f => f.Id)
                .Take(RecoveryBatchSize)
                .ToListAsync(cancellationToken);

            var recovered = 0;

            foreach (var id in ids)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    if (await ProcessPendingDeletionAsync(id, cancellationToken))
                    {
                        recovered++;
                    }
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    _logger.LogError(exception, "بازیابی حذف فایل {FileId} ناموفق بود.", id);
                }
            }

            return recovered;
        }

        public async Task<int> RecoverPendingUploadsAsync(CancellationToken cancellationToken = default)
        {
            var cutoff = DateTime.UtcNow - UploadLeaseTimeout;

            var ids = await _context.FileAssets
                .AsNoTracking()
                .Where(f => f.IsUploading && f.UploadStartedAt != null && f.UploadStartedAt < cutoff)
                .OrderBy(f => f.UploadStartedAt)
                .Select(f => f.Id)
                .Take(RecoveryBatchSize)
                .ToListAsync(cancellationToken);

            var recovered = 0;

            foreach (var id in ids)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    if (await ProcessPendingUploadAsync(id, cutoff, cancellationToken))
                    {
                        recovered++;
                    }
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    _logger.LogError(exception, "بازیابی آپلود ناقص فایل {FileId} ناموفق بود.", id);
                }
            }

            return recovered;
        }

        public async Task<int> CleanupUnusedAsync(TimeSpan olderThan, CancellationToken cancellationToken = default)
        {
            var cutoff = DateTime.UtcNow - olderThan;

            var ids = await _context.FileAssets
                .AsNoTracking()
                .Where(f => !f.IsUploading && !f.IsDeleting && f.CreatedAt < cutoff && !f.ProductFiles.Any())
                .OrderBy(f => f.CreatedAt)
                .Select(f => f.Id)
                .Take(RecoveryBatchSize)
                .ToListAsync(cancellationToken);

            var cleaned = 0;

            foreach (var id in ids)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    await DeleteUnusedAsync(id, cancellationToken);

                    cleaned++;
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (ConflictException exception)
                {
                    _logger.LogWarning(exception, "حذف فایل {FileId} انجام نشد.", id);
                }
                catch (Exception exception)
                {
                    _logger.LogError(exception, "پاک‌سازی فایل {FileId} با خطا مواجه شد.", id);
                }
            }

            return cleaned;
        }

        public async Task<int> CleanupOrphansAsync(TimeSpan minAge, CancellationToken cancellationToken = default)
        {
            var stored = _storage.List();

            if (stored.Count == 0)
            {
                return 0;
            }

            var threshold = DateTime.UtcNow - minAge;

            var candidates = stored.Where(s => s.LastWriteUtc < threshold).ToList();

            if (candidates.Count == 0)
            {
                return 0;
            }

            var referenced = (await _context.FileAssets
                .AsNoTracking()
                .Select(f => f.StorageKey)
                .ToListAsync(cancellationToken))
                .ToHashSet(StringComparer.Ordinal);

            var removed = 0;

            foreach (var item in candidates.Where(c => !referenced.Contains(c.Key)))
            {
                if (await _context.FileAssets.AnyAsync(f => f.StorageKey == item.Key, cancellationToken))
                {
                    continue;
                }

                _storage.Delete(item.Key);

                removed++;
            }

            return removed;
        }
    }
}
