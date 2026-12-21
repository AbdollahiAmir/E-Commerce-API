using Microsoft.EntityFrameworkCore;
using Shop_API.Data;

namespace Shop_API.Logics.Helpers.FileHelpers
{
    public static class FileLockHelper
    {
        public static async Task<bool> LockAsync(AppDbContext context, Guid fileId, CancellationToken cancellationToken = default)
        {
            if (context.Database.CurrentTransaction == null)
            {
                throw new InvalidOperationException("قفل فایل باید داخل تراکنش پایگاه داده گرفته شود.");
            }

            var locked = await context.Database
                .SqlQuery<Guid>($"SELECT [Id] AS [Value] FROM [FileAssets] WITH (UPDLOCK, HOLDLOCK, ROWLOCK) WHERE [Id] = {fileId}")
                .ToListAsync(cancellationToken);

            return locked.Count > 0;
        }

        public static async Task EnsureAvailableAsync(AppDbContext context, Guid fileId, CancellationToken cancellationToken = default)
        {
            if (!await LockAsync(context, fileId, cancellationToken))
            {
                throw new ArgumentException("فایل انتخاب‌شده یافت نشد یا در حال پردازش است.");
            }

            var available = await context.FileAssets
                .AnyAsync(f => f.Id == fileId && !f.IsDeleting && !f.IsUploading, cancellationToken);

            if (!available)
            {
                throw new ArgumentException("فایل انتخاب‌شده یافت نشد یا در حال پردازش است.");
            }
        }
    }
}
