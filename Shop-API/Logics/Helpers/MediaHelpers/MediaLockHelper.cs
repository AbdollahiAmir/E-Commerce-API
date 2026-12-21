using Microsoft.EntityFrameworkCore;
using Shop_API.Data;

namespace Shop_API.Logics.Helpers.MediaHelpers
{
    public static class MediaLockHelper
    {
        public static async Task<bool> LockAsync(
            AppDbContext context,
            Guid mediaId,
            CancellationToken cancellationToken = default)
        {
            if (context.Database.CurrentTransaction == null)
            {
                throw new InvalidOperationException(
                    "قفل رسانه باید داخل تراکنش پایگاه داده گرفته شود.");
            }

            var locked = await context.Database
                .SqlQuery<Guid>(
                    $"SELECT [Id] AS [Value] FROM [Media] WITH (UPDLOCK, HOLDLOCK, ROWLOCK) WHERE [Id] = {mediaId}")
                .ToListAsync(cancellationToken);

            return locked.Count > 0;
        }

        public static async Task EnsureAvailableAsync(
            AppDbContext context,
            Guid mediaId,
            CancellationToken cancellationToken = default)
        {
            var locked = await LockAsync(
                context,
                mediaId,
                cancellationToken);

            if (!locked)
            {
                throw new ArgumentException(
                    "تصویر انتخاب‌شده یافت نشد یا در حال پردازش است.");
            }

            var available = await context.Media
                .AnyAsync(
                    m => m.Id == mediaId &&
                         !m.IsDeleting &&
                         !m.IsUploading,
                    cancellationToken);

            if (!available)
            {
                throw new ArgumentException(
                    "تصویر انتخاب‌شده یافت نشد یا در حال پردازش است.");
            }
        }
    }
}