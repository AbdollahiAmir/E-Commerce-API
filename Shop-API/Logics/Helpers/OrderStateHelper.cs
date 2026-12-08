using Microsoft.EntityFrameworkCore;
using Shop_API.Data;
using Shop_API.Exceptions;
using Shop_API.Models.OrderModels;

namespace Shop_API.Logics.Services.ShopServices
{
    public static class OrderStateHelper
    {
        public static async Task<Order> LockOrderAsync(this AppDbContext context, int orderId, CancellationToken cancellationToken)
        {
            var locked = await context.Database
                .SqlQuery<int>($"SELECT [Id] AS [Value] FROM [Orders] WITH (UPDLOCK, ROWLOCK) WHERE [Id] = {orderId}")
                .ToListAsync(cancellationToken);

            if (locked.Count == 0)
            {
                throw new NotFoundException("سفارش مورد نظر یافت نشد.");
            }

            var order = await context.Orders.FirstAsync(o => o.Id == orderId, cancellationToken);

            await context.Entry(order).ReloadAsync(cancellationToken);

            return order;
        }

        public static void AddHistory(this Order order, OrderStatus? from, int? userId, DateTime now, string? note = null)
        {
            order.History.Add(new OrderStatusHistory
            {
                FromStatus = from,
                ToStatus = order.Status,
                ChangedByUserId = userId,
                Note = note,
                CreatedAt = now
            });
        }

        public static void SetStatus(this Order order, OrderStatus status, int? userId, DateTime now, string? note = null)
        {
            var from = order.Status;

            order.Status = status;
            order.UpdatedAt = now;

            order.AddHistory(from, userId, now, note);
        }

        public static void CompleteIfDigital(this Order order, DateTime now)
        {
            if (!order.IsDigitalOnly)
            {
                return;
            }

            order.SetStatus(OrderStatus.Delivered, null, now, "تحویل خودکار محصول دانلودی");
            order.DeliveredAt = now;
        }

        public static async Task RestoreStockAsync(this AppDbContext context, int orderId, CancellationToken cancellationToken)
        {
            var items = await context.OrderItems
                .AsNoTracking()
                .Where(i => i.OrderId == orderId && i.ProductVariantId != null && !i.IsDownloadable)
                .OrderBy(i => i.ProductVariantId)
                .Select(i => new { VariantId = i.ProductVariantId!.Value, i.Quantity })
                .ToListAsync(cancellationToken);

            foreach (var item in items)
            {
                var quantity = item.Quantity;

                await context.ProductVariants
                    .Where(v => v.Id == item.VariantId)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(v => v.StockQuantity, v => v.StockQuantity + quantity), cancellationToken);
            }
        }
    }
}