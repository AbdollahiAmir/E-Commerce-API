using Microsoft.EntityFrameworkCore;
using Shop_API.DTOs.CartDTOs;
using Shop_API.Data;
using Shop_API.Exceptions;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.ProductHelpers;
using Shop_API.Logics.IServices.ICartServices;
using Shop_API.Models.CartModels;

namespace Shop_API.Logics.Services.CartServices
{
    public class CartService : ICartService
    {
        public const int MaxItems = 50;
        private const int MaxQuantity = 100;

        private readonly AppDbContext _context;

        public CartService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<CartDto> GetAsync(int userId, CancellationToken cancellationToken = default)
        {
            var items = await _context.CartItems
                .AsNoTracking()
                .Where(c => c.UserId == userId)
                .OrderBy(c => c.Id)
                .ToListAsync(cancellationToken);

            var variants = await _context.LoadVariantSnapshotsAsync(items.Select(i => i.ProductVariantId).ToList(), cancellationToken);

            var result = new CartDto();

            foreach (var item in items)
            {
                if (!variants.TryGetValue(item.ProductVariantId, out var variant))
                {
                    continue;
                }

                var available = variant.IsSellable ? Math.Min(variant.Stock, MaxQuantity) : 0;

                result.Items.Add(new CartItemDto
                {
                    VariantId = variant.Id,
                    ProductId = variant.ProductId,
                    ProductName = variant.ProductName,
                    Sku = variant.Sku,
                    VariantTitle = variant.Title,
                    ImageMediaId = variant.ImageMediaId,
                    UnitPrice = variant.Price,
                    Quantity = item.Quantity,
                    LineTotal = variant.Price * item.Quantity,
                    AvailableQuantity = available,
                    IsAvailable = item.Quantity <= available,
                    IsDownloadable = variant.IsDownloadable
                });
            }

            result.ItemsTotal = result.Items.Where(i => i.IsAvailable).Sum(i => i.LineTotal);

            result.CanCheckout = result.Items.Count > 0 && result.Items.All(i => i.IsAvailable);

            result.RequiresShipping = result.Items.Any(i => !i.IsDownloadable);

            return result;
        }

        public async Task<CartDto> SetItemAsync(int userId, int variantId, int quantity, CancellationToken cancellationToken = default)
        {
            if (quantity < 1 || quantity > MaxQuantity)
            {
                throw new ArgumentException($"تعداد باید بین ۱ تا {MaxQuantity} باشد.");
            }

            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            await _context.LockUserRowAsync(userId, cancellationToken);

            var variants = await _context.LoadVariantSnapshotsAsync([variantId], cancellationToken);

            if (!variants.TryGetValue(variantId, out var variant) || !variant.IsSellable)
            {
                throw new NotFoundException("این کالا در دسترس نیست.");
            }

            if (variant.IsDownloadable && quantity > 1)
            {
                throw new ConflictException("از هر محصول دانلودی فقط یک عدد قابل خرید است.");
            }

            if (quantity > variant.Stock)
            {
                throw new ConflictException($"موجودی این کالا {variant.Stock} عدد است.");
            }

            var item = await _context.CartItems.FirstOrDefaultAsync(c => c.UserId == userId && c.ProductVariantId == variantId, cancellationToken);

            if (item == null)
            {
                if (await _context.CartItems.CountAsync(c => c.UserId == userId, cancellationToken) >= MaxItems)
                {
                    throw new ConflictException($"سبد خرید حداکثر {MaxItems} قلم دارد.");
                }

                _context.CartItems.Add(new CartItem { UserId = userId, ProductVariantId = variantId, Quantity = quantity });
            }
            else
            {
                item.Quantity = quantity;
            }

            await _context.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return await GetAsync(userId, cancellationToken);
        }

        public async Task<CartDto> RemoveItemAsync(int userId, int variantId, CancellationToken cancellationToken = default)
        {
            await _context.CartItems
                .Where(c => c.UserId == userId && c.ProductVariantId == variantId)
                .ExecuteDeleteAsync(cancellationToken);

            return await GetAsync(userId, cancellationToken);
        }

        public async Task ClearAsync(int userId, CancellationToken cancellationToken = default)
        {
            await _context.CartItems.Where(c => c.UserId == userId).ExecuteDeleteAsync(cancellationToken);
        }

        public async Task<MergeCartResultDto> MergeAsync(int userId, MergeCartDto dto, CancellationToken cancellationToken = default)
        {
            if (dto.Items.Any(i => i is null))
            {
                throw new ArgumentException("اقلام سبد نامعتبر است.");
            }

            var requested = dto.Items
                .GroupBy(i => i.VariantId)
                .ToDictionary(g => g.Key, g => g.Max(i => i.Quantity));

            var result = new MergeCartResultDto();

            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            await _context.LockUserRowAsync(userId, cancellationToken);

            var existing = await _context.CartItems.Where(c => c.UserId == userId).ToDictionaryAsync(c => c.ProductVariantId, cancellationToken);

            var variants = await _context.LoadVariantSnapshotsAsync(requested.Keys.ToList(), cancellationToken);

            var count = existing.Count;

            foreach (var (variantId, quantity) in requested)
            {
                var found = existing.TryGetValue(variantId, out var item);

                if (!variants.TryGetValue(variantId, out var variant) || !variant.IsSellable || variant.Stock == 0 || (!found && count >= MaxItems))
                {
                    result.SkippedVariantIds.Add(variantId);

                    continue;
                }

                var wanted = Math.Max(quantity, item?.Quantity ?? 0);

                var allowed = Math.Min(wanted, Math.Min(variant.Stock, MaxQuantity));

                if (allowed < wanted)
                {
                    result.ReducedVariantIds.Add(variantId);
                }

                if (item == null)
                {
                    _context.CartItems.Add(new CartItem { UserId = userId, ProductVariantId = variantId, Quantity = allowed });

                    count++;
                }
                else
                {
                    item.Quantity = allowed;
                }
            }

            await _context.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            result.Cart = await GetAsync(userId, cancellationToken);

            return result;
        }
    }
}