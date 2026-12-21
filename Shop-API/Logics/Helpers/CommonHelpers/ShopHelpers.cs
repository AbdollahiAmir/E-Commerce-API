using Microsoft.EntityFrameworkCore;
using Shop_API.Data;
using Shop_API.Exceptions;
using Shop_API.Logics.Helpers.VariantHelpers;
using Shop_API.Models.AttributeModels;
using Shop_API.Models.ProductModels;

namespace Shop_API.Logics.Helpers.CommonHelpers
{
    public static class ShopHelpers
    {
        public const int MaxPageSize = 100;

        public static async Task LockUserRowAsync(this AppDbContext context, int userId, CancellationToken cancellationToken)
        {
            var locked = await context.Database
                .SqlQuery<int>($"SELECT [Id] AS [Value] FROM [Users] WITH (UPDLOCK, ROWLOCK) WHERE [Id] = {userId}")
                .ToListAsync(cancellationToken);

            if (locked.Count == 0)
            {
                throw new UnauthorizedException("نشست شما معتبر نیست. لطفاً دوباره وارد شوید.");
            }
        }

        public static async Task<Dictionary<int, VariantSnapshot>> LoadVariantSnapshotsAsync(this AppDbContext context, List<int> variantIds, CancellationToken cancellationToken)
        {
            var rows = await context.ProductVariants
                .AsNoTracking()
                .Where(v => variantIds.Contains(v.Id))
                .Select(v => new
                {
                    v.Id,
                    v.ProductId,
                    ProductName = v.Product.Name,
                    v.SKU,
                    v.Price,
                    v.StockQuantity,
                    v.CostPrice,
                    v.Product.DownloadLimit,
                    v.Product.DownloadExpiryDays,
                    IsDownloadable = v.Product.Type == ProductType.Downloadable,
                    HasFiles = v.Product.Files.Any(),
                    IsSellable = v.IsActive && v.Product.IsActive,
                    ImageMediaId = v.UseProductImages
                        ? v.Product.Images.Where(i => i.IsMain).Select(i => (Guid?)i.MediaId).FirstOrDefault()
                        : v.Images.Where(i => i.IsMain).Select(i => (Guid?)i.MediaId).FirstOrDefault(),
                    Attributes = v.AttributeValues
                        .OrderBy(a => a.ProductAttribute.Name)
                        .Select(a => new { a.ProductAttribute.Name, a.Value })
                        .ToList()
                })
                .ToListAsync(cancellationToken);

            return rows.ToDictionary(r => r.Id, r => new VariantSnapshot(
                r.Id,
                r.ProductId,
                r.ProductName,
                r.SKU,
                r.Attributes.Count == 0 ? null : string.Join("، ", r.Attributes.Select(a => $"{a.Name}: {a.Value}")),
                r.ImageMediaId,
                r.Price,
                r.IsDownloadable ? 1 : r.StockQuantity,
                r.IsSellable && (!r.IsDownloadable || r.HasFiles),
                r.IsDownloadable,
                r.CostPrice,
                r.DownloadLimit,
                r.DownloadExpiryDays));
        }

        public static int ToSkip(int page, int pageSize)
        {
            if (page < 1)
            {
                throw new ArgumentException("شماره صفحه باید بزرگ‌تر یا مساوی ۱ باشد.");
            }

            if (pageSize < 1 || pageSize > MaxPageSize)
            {
                throw new ArgumentException($"تعداد آیتم‌های هر صفحه باید بین ۱ تا {MaxPageSize} باشد.");
            }

            var skip = (long)(page - 1) * pageSize;

            if (skip > int.MaxValue)
            {
                throw new ArgumentException("شماره صفحه معتبر نیست.");
            }

            return (int)skip;
        }
    }
}
