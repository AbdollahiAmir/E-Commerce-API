using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Shop_API.DTOs.DownloadDTOs;
using Shop_API.Data;
using Shop_API.Exceptions;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.ProductHelpers;
using Shop_API.Logics.IServices.IDownloadServices;
using Shop_API.Logics.IServices.IProductServices;
using Shop_API.Models.DownloadModels;
using Shop_API.Models.OrderModels;
using Shop_API.Options;
using System.Globalization;
using System.Security.Cryptography;

namespace Shop_API.Logics.Services.DownloadServices
{
    public class DownloadService : IDownloadService
    {
        private readonly AppDbContext _context;
        private readonly IDownloadStorage _storage;
        private readonly ITimeLimitedDataProtector _protector;
        private readonly DownloadStorageOptions _options;

        public DownloadService(AppDbContext context, IDownloadStorage storage, IDataProtectionProvider protection, IOptions<DownloadStorageOptions> options)
        {
            _context = context;
            _storage = storage;
            _protector = protection.CreateProtector("Shop.Downloads").ToTimeLimitedDataProtector();
            _options = options.Value;
        }

        private IQueryable<OrderItem> Purchased(int userId)
        {
            return _context.OrderItems
                .AsNoTracking()
                .Where(i => i.IsDownloadable && i.Order.UserId == userId
                    && (i.Order.Status == OrderStatus.Paid
                        || i.Order.Status == OrderStatus.Processing
                        || i.Order.Status == OrderStatus.Shipped
                        || i.Order.Status == OrderStatus.Delivered));
        }

        private static DateTime? ExpiryOf(DateTime? paidAt, int? days)
            => paidAt.HasValue && days.HasValue ? paidAt.Value.AddDays(days.Value) : null;

        public async Task<IReadOnlyList<PurchasedDownloadDto>> GetMineAsync(int userId, CancellationToken cancellationToken = default)
        {
            var items = await Purchased(userId)
                .OrderByDescending(i => i.Id)
                .Select(i => new
                {
                    i.Id,
                    i.OrderId,
                    i.ProductId,
                    i.ProductName,
                    i.DownloadLimit,
                    i.DownloadExpiryDays,
                    i.Order.PaidAt
                })
                .ToListAsync(cancellationToken);

            var productIds = items.Select(i => i.ProductId).Distinct().ToList();

            var itemIds = items.Select(i => i.Id).ToList();

            var files = await _context.ProductFiles
                .AsNoTracking()
                .Where(f => productIds.Contains(f.ProductId))
                .OrderBy(f => f.Id)
                .Select(f => new
                {
                    f.Id,
                    f.ProductId,
                    f.Title,
                    Size = f.FileAsset != null ? (long?)f.FileAsset.Size : null
                })
                .ToListAsync(cancellationToken);

            var records = await _context.DownloadRecords
                .AsNoTracking()
                .Where(r => itemIds.Contains(r.OrderItemId))
                .ToListAsync(cancellationToken);

            var now = DateTime.UtcNow;

            return items.Select(i =>
            {
                var expiresAt = ExpiryOf(i.PaidAt, i.DownloadExpiryDays);

                return new PurchasedDownloadDto
                {
                    OrderId = i.OrderId,
                    OrderItemId = i.Id,
                    ProductId = i.ProductId,
                    ProductName = i.ProductName,
                    ExpiresAt = expiresAt,
                    IsExpired = expiresAt < now,
                    Files = files
                        .Where(f => f.ProductId == i.ProductId)
                        .Select(f => new PurchasedFileDto
                        {
                            FileId = f.Id,
                            Title = f.Title,
                            Size = f.Size,
                            RemainingDownloads = i.DownloadLimit is int limit
                                ? Math.Max(0, limit - (records.FirstOrDefault(r => r.OrderItemId == i.Id && r.ProductFileId == f.Id)?.Count ?? 0))
                                : null
                        })
                        .ToList()
                };
            }).ToList();
        }

        public async Task<(string? ExternalUrl, string? Token)> CreateLinkAsync(int userId, int orderItemId, int fileId, CancellationToken cancellationToken = default)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            await _context.LockUserRowAsync(userId, cancellationToken);

            var item = await Purchased(userId)
                .Where(i => i.Id == orderItemId)
                .Select(i => new { i.ProductId, i.DownloadLimit, i.DownloadExpiryDays, i.Order.PaidAt })
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundException("خرید مورد نظر یافت نشد.");

            if (ExpiryOf(item.PaidAt, item.DownloadExpiryDays) < DateTime.UtcNow)
            {
                throw new ConflictException("مهلت دانلود این محصول تمام شده است.");
            }

            var file = await _context.ProductFiles
                .AsNoTracking()
                .FirstOrDefaultAsync(f => f.Id == fileId && f.ProductId == item.ProductId, cancellationToken)
                ?? throw new NotFoundException("فایل مورد نظر یافت نشد.");

            var record = await _context.DownloadRecords
                .FirstOrDefaultAsync(r => r.OrderItemId == orderItemId && r.ProductFileId == fileId, cancellationToken);

            if (record == null)
            {
                record = new DownloadRecord { OrderItemId = orderItemId, ProductFileId = fileId };

                _context.DownloadRecords.Add(record);
            }

            if (item.DownloadLimit is int limit && record.Count >= limit)
            {
                throw new ConflictException("تعداد دفعات مجاز دانلود این فایل تمام شده است.");
            }

            record.Count++;
            record.LastDownloadedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            if (file.ExternalUrl != null)
            {
                return (file.ExternalUrl, null);
            }

            var token = _protector.Protect(
                file.Id.ToString(CultureInfo.InvariantCulture),
                TimeSpan.FromMinutes(_options.LinkLifetimeMinutes));

            return (null, token);
        }

        public async Task<(Stream Stream, string FileName)> OpenAsync(string token, CancellationToken cancellationToken = default)
        {
            int fileId;

            try
            {
                fileId = int.Parse(_protector.Unprotect(token), CultureInfo.InvariantCulture);
            }
            catch (CryptographicException)
            {
                throw new NotFoundException("لینک دانلود نامعتبر یا منقضی شده است.");
            }

            var file = await _context.ProductFiles
                .AsNoTracking()
                .Where(f => f.Id == fileId && f.FileAsset != null)
                .Select(f => new { f.FileAsset!.StorageKey, f.FileAsset.OriginalFileName })
                .FirstOrDefaultAsync(cancellationToken);

            var stream = file == null ? null : _storage.OpenRead(file.StorageKey);

            if (stream == null)
            {
                throw new NotFoundException("فایل مورد نظر یافت نشد.");
            }

            return (stream, file!.OriginalFileName);
        }
    }
}
