using Microsoft.EntityFrameworkCore;
using Shop_API.Data;
using Shop_API.Exceptions;

namespace Shop_API.Logics.Helpers.ProductHelpers
{
    public static class ProductActivation
    {
        public static async Task LockProductAsync(this AppDbContext context, int productId, CancellationToken cancellationToken)
        {
            var locked = await context.Database
                .SqlQuery<int>($"SELECT [Id] AS [Value] FROM [Products] WITH (UPDLOCK, ROWLOCK) WHERE [Id] = {productId}")
                .ToListAsync(cancellationToken);

            if (locked.Count == 0)
            {
                throw new NotFoundException("محصول مورد نظر یافت نشد.");
            }
        }

        public static Task<int> DeactivateIfNoActiveVariantAsync(this AppDbContext context, int productId, CancellationToken cancellationToken)
        {
            var now = DateTime.UtcNow;

            return context.Products
                .Where(p => p.Id == productId && p.IsActive && !p.Variants.Any(v => v.IsActive))
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(p => p.IsActive, false)
                    .SetProperty(p => p.UpdatedAt, (DateTime?)now), cancellationToken);
        }
    }
}
