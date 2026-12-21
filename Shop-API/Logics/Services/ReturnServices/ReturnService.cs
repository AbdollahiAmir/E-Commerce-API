using Microsoft.EntityFrameworkCore;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.DTOs.ReturnDTOs;
using Shop_API.Data;
using Shop_API.Exceptions;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.OrderHelpers;
using Shop_API.Logics.Helpers.ProductHelpers;
using Shop_API.Logics.IServices.IReturnServices;
using Shop_API.Models.OrderModels;
using Shop_API.Models.ReturnModels;

namespace Shop_API.Logics.Services.ReturnServices
{
    public class ReturnService : IReturnService
    {
        private const string NotFoundMessage = "درخواست مرجوعی یافت نشد.";
        private const string OrderNotFoundMessage = "سفارش مورد نظر یافت نشد.";

        private readonly AppDbContext _context;

        public ReturnService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<ReturnDto> CreateAsync(int userId, int orderId, CreateReturnDto dto, CancellationToken cancellationToken = default)
        {
            if (dto.Items.Any(i => i is null) || dto.Items.Select(i => i.OrderItemId).Distinct().Count() != dto.Items.Count)
            {
                throw new ArgumentException("اقلام مرجوعی نامعتبر یا تکراری است.");
            }

            var reason = dto.Reason.Trim();

            if (reason.Length < 5)
            {
                throw new ArgumentException("دلیل مرجوعی کوتاه است.");
            }

            if (!await _context.Orders.AnyAsync(o => o.Id == orderId && o.UserId == userId, cancellationToken))
            {
                throw new NotFoundException(OrderNotFoundMessage);
            }

            var request = new ReturnRequest
            {
                OrderId = orderId,
                Status = ReturnStatus.Requested,
                Reason = reason,
                CreatedAt = DateTime.UtcNow
            };

            await using (var transaction = await _context.Database.BeginTransactionAsync(cancellationToken))
            {
                var order = await _context.LockOrderAsync(orderId, cancellationToken);

                if (order.Status != OrderStatus.Delivered)
                {
                    throw new ConflictException("فقط سفارش تحویل‌شده قابل مرجوع کردن است.");
                }

                if (order.ReturnDeadline == null || order.ReturnDeadline < DateTime.UtcNow)
                {
                    throw new ConflictException("مهلت مرجوعی این سفارش به پایان رسیده است.");
                }

                var orderItems = await _context.OrderItems
                    .AsNoTracking()
                    .Where(i => i.OrderId == orderId)
                    .ToDictionaryAsync(i => i.Id, cancellationToken);

                var returned = await _context.ReturnItems
                    .Where(i => i.ReturnRequest.OrderId == orderId
                        && i.ReturnRequest.Status != ReturnStatus.Rejected
                        && i.ReturnRequest.Status != ReturnStatus.Cancelled)
                    .GroupBy(i => i.OrderItemId)
                    .Select(g => new { OrderItemId = g.Key, Quantity = g.Sum(i => i.Quantity) })
                    .ToDictionaryAsync(i => i.OrderItemId, i => i.Quantity, cancellationToken);

                foreach (var item in dto.Items)
                {
                    if (!orderItems.TryGetValue(item.OrderItemId, out var orderItem))
                    {
                        throw new ArgumentException("یکی از اقلام انتخاب‌شده متعلق به این سفارش نیست.");
                    }

                    if (orderItem.IsDownloadable)
                    {
                        throw new ConflictException($"محصول دانلودی «{orderItem.ProductName}» قابل مرجوع کردن نیست.");
                    }

                    if (item.Quantity > orderItem.Quantity - returned.GetValueOrDefault(item.OrderItemId))
                    {
                        throw new ConflictException($"تعداد مرجوعی «{orderItem.ProductName}» بیشتر از تعداد قابل مرجوع است.");
                    }

                    request.Items.Add(new ReturnItem { OrderItemId = item.OrderItemId, Quantity = item.Quantity });
                }

                _context.ReturnRequests.Add(request);

                await _context.SaveChangesAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);
            }

            return await GetByIdAsync(userId, request.Id, cancellationToken);
        }

        public async Task<PagedResult<ReturnListDto>> GetPagedAsync(int? userId, int page, int pageSize, ReturnStatus? status, int? orderId, CancellationToken cancellationToken = default)
        {
            var skip = ShopHelpers.ToSkip(page, pageSize);

            var query = _context.ReturnRequests.AsNoTracking();

            if (userId.HasValue)
            {
                query = query.Where(r => r.Order.UserId == userId.Value);
            }

            if (status.HasValue)
            {
                query = query.Where(r => r.Status == status.Value);
            }

            if (orderId.HasValue)
            {
                query = query.Where(r => r.OrderId == orderId.Value);
            }

            var totalCount = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderByDescending(r => r.Id)
                .Skip(skip)
                .Take(pageSize)
                .Select(r => new ReturnListDto
                {
                    Id = r.Id,
                    OrderId = r.OrderId,
                    UserId = r.Order.UserId,
                    Status = r.Status,
                    ItemCount = r.Items.Sum(i => i.Quantity),
                    RefundAmount = r.RefundAmount,
                    CreatedAt = r.CreatedAt
                })
                .ToListAsync(cancellationToken);

            return new PagedResult<ReturnListDto>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        public async Task<ReturnDto> GetByIdAsync(int? userId, int id, CancellationToken cancellationToken = default)
        {
            var request = await _context.ReturnRequests
                .AsNoTracking()
                .Include(r => r.Order)
                .Include(r => r.Items)
                .ThenInclude(i => i.OrderItem)
                .FirstOrDefaultAsync(r => r.Id == id && (userId == null || r.Order.UserId == userId), cancellationToken)
                ?? throw new NotFoundException(NotFoundMessage);

            var isAdmin = userId == null;

            var names = new Dictionary<int, string>();

            if (isAdmin)
            {
                var userIds = new[] { request.ClosedByUserId, request.ReviewedByUserId, request.ReceivedByUserId, request.RefundedByUserId }
                    .OfType<int>()
                    .Distinct()
                    .ToList();

                names = await _context.Users
                    .AsNoTracking()
                    .Where(u => userIds.Contains(u.Id))
                    .ToDictionaryAsync(u => u.Id, u => u.FullName, cancellationToken);
            }

            return new ReturnDto
            {
                Id = request.Id,
                OrderId = request.OrderId,
                UserId = request.Order.UserId,
                Status = request.Status,
                Reason = request.Reason,
                AdminNote = request.AdminNote,
                ItemsValue = ItemsValue(request),
                ShippingCost = request.Order.ShippingCost,
                MaxRefundAmount = isAdmin && request.Status == ReturnStatus.Received
                    ? await MaxRefundAsync(request, request.Order, cancellationToken)
                    : null,
                RefundAmount = request.RefundAmount,
                RefundReference = request.RefundReference,
                ClosedByUserId = isAdmin ? request.ClosedByUserId : null,
                ClosedByName = request.ClosedByUserId is int closedBy ? names.GetValueOrDefault(closedBy) : null,
                ClosedAt = request.ClosedAt,
                ReviewedByUserId = isAdmin ? request.ReviewedByUserId : null,
                ReviewedByName = request.ReviewedByUserId is int reviewedBy ? names.GetValueOrDefault(reviewedBy) : null,
                ReviewedAt = request.ReviewedAt,
                ReceivedByUserId = isAdmin ? request.ReceivedByUserId : null,
                ReceivedByName = request.ReceivedByUserId is int receivedBy ? names.GetValueOrDefault(receivedBy) : null,
                ReceivedAt = request.ReceivedAt,
                RefundedByUserId = isAdmin ? request.RefundedByUserId : null,
                RefundedByName = request.RefundedByUserId is int refundedBy ? names.GetValueOrDefault(refundedBy) : null,
                RefundedAt = request.RefundedAt,
                CreatedAt = request.CreatedAt,
                RowVersion = request.RowVersion,
                Items = request.Items.OrderBy(i => i.Id).Select(i => new ReturnItemDto
                {
                    OrderItemId = i.OrderItemId,
                    ProductName = i.OrderItem.ProductName,
                    Sku = i.OrderItem.Sku,
                    VariantTitle = i.OrderItem.VariantTitle,
                    UnitPrice = i.OrderItem.UnitPrice,
                    NetValue = NetValue(i.OrderItem, i.Quantity),
                    Quantity = i.Quantity,
                    Restocked = i.Restocked
                }).ToList()
            };
        }

        public async Task<ReturnDto> CancelAsync(int userId, int id, CancellationToken cancellationToken = default)
        {
            if (!await _context.ReturnRequests.AnyAsync(r => r.Id == id && r.Order.UserId == userId, cancellationToken))
            {
                throw new NotFoundException(NotFoundMessage);
            }

            await ChangeAsync(id, null, ReturnStatus.Requested, (request, _) =>
            {
                request.Status = ReturnStatus.Cancelled;

                return Task.CompletedTask;
            }, cancellationToken);

            return await GetByIdAsync(userId, id, cancellationToken);
        }

        public async Task<ReturnDto> ApproveAsync(int id, int adminId, ApproveReturnDto dto, CancellationToken cancellationToken = default)
        {
            await ChangeAsync(id, dto.RowVersion, ReturnStatus.Requested, (request, _) =>
            {
                request.Status = ReturnStatus.Approved;
                request.AdminNote = string.IsNullOrWhiteSpace(dto.Note) ? null : dto.Note.Trim();
                request.ReviewedByUserId = adminId;
                request.ReviewedAt = DateTime.UtcNow;

                return Task.CompletedTask;
            }, cancellationToken);

            return await GetByIdAsync(null, id, cancellationToken);
        }

        public async Task<ReturnDto> RejectAsync(int id, int adminId, RejectReturnDto dto, CancellationToken cancellationToken = default)
        {
            await ChangeAsync(id, dto.RowVersion, ReturnStatus.Requested, (request, _) =>
            {
                request.Status = ReturnStatus.Rejected;
                request.AdminNote = dto.Note.Trim();
                request.ReviewedByUserId = adminId;
                request.ReviewedAt = DateTime.UtcNow;

                return Task.CompletedTask;
            }, cancellationToken);

            return await GetByIdAsync(null, id, cancellationToken);
        }

        public async Task<ReturnDto> CloseAsync(int id, int adminId, CloseReturnDto dto, CancellationToken cancellationToken = default)
        {
            await ChangeAsync(id, dto.RowVersion, ReturnStatus.Approved, (request, _) =>
            {
                request.Status = ReturnStatus.Cancelled;
                request.AdminNote = dto.Note.Trim();
                request.ClosedByUserId = adminId;
                request.ClosedAt = DateTime.UtcNow;

                return Task.CompletedTask;
            }, cancellationToken);

            return await GetByIdAsync(null, id, cancellationToken);
        }

        public async Task<ReturnDto> ReceiveAsync(int id, int adminId, ReceiveReturnDto dto, CancellationToken cancellationToken = default)
        {
            var restock = (dto.RestockOrderItemIds ?? []).ToHashSet();

            await ChangeAsync(id, dto.RowVersion, ReturnStatus.Approved, async (request, _) =>
            {
                if (restock.Any(orderItemId => request.Items.All(i => i.OrderItemId != orderItemId)))
                {
                    throw new ArgumentException("یکی از اقلام انتخاب‌شده متعلق به این مرجوعی نیست.");
                }

                var items = request.Items
                    .Where(i => restock.Contains(i.OrderItemId) && i.OrderItem.ProductVariantId != null)
                    .OrderBy(i => i.OrderItem.ProductVariantId);

                foreach (var item in items)
                {
                    var variantId = item.OrderItem.ProductVariantId!.Value;
                    var quantity = item.Quantity;

                    var updated = await _context.ProductVariants
                        .Where(v => v.Id == variantId)
                        .ExecuteUpdateAsync(setters => setters.SetProperty(v => v.StockQuantity, v => v.StockQuantity + quantity), cancellationToken);

                    item.Restocked = updated > 0;
                }

                request.Status = ReturnStatus.Received;
                request.ReceivedByUserId = adminId;
                request.ReceivedAt = DateTime.UtcNow;
            }, cancellationToken);

            return await GetByIdAsync(null, id, cancellationToken);
        }

        public async Task<ReturnDto> RefundAsync(int id, int adminId, RefundReturnDto dto, CancellationToken cancellationToken = default)
        {
            var amount = dto.Amount!.Value;

            var reference = dto.Reference.Trim();

            await ChangeAsync(id, dto.RowVersion, ReturnStatus.Received, async (request, order) =>
            {
                var max = await MaxRefundAsync(request, order, cancellationToken);

                if (amount <= 0 || amount > max)
                {
                    throw new ArgumentException($"مبلغ بازگشتی باید بیشتر از صفر و حداکثر {max:0.##} باشد.");
                }

                request.Status = ReturnStatus.Refunded;
                request.RefundAmount = amount;
                request.RefundReference = reference;
                request.RefundedByUserId = adminId;
                request.RefundedAt = DateTime.UtcNow;
            }, cancellationToken);

            return await GetByIdAsync(null, id, cancellationToken);
        }

        private async Task ChangeAsync(int id, byte[]? rowVersion, ReturnStatus expected, Func<ReturnRequest, Order, Task> apply, CancellationToken cancellationToken)
        {
            var orderId = await _context.ReturnRequests
                .Where(r => r.Id == id)
                .Select(r => (int?)r.OrderId)
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundException(NotFoundMessage);

            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            var order = await _context.LockOrderAsync(orderId, cancellationToken);

            var request = await _context.ReturnRequests
                .Include(r => r.Items)
                .ThenInclude(i => i.OrderItem)
                .FirstAsync(r => r.Id == id, cancellationToken);

            if (rowVersion != null)
            {
                RowVersionGuard.EnsureCurrent(request.RowVersion, rowVersion);
            }

            if (request.Status != expected)
            {
                throw new ConflictException("وضعیت درخواست مرجوعی اجازه‌ی این عملیات را نمی‌دهد.");
            }

            await apply(request, order);

            request.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);
        }

        private static decimal ItemsValue(ReturnRequest request)
        {
            return request.Items.Sum(i => NetValue(i.OrderItem, i.Quantity));
        }

        private static decimal NetValue(OrderItem item, int quantity)
        {
            var lineNet = item.UnitPrice * item.Quantity - item.DiscountAmount;

            return Math.Floor(lineNet * quantity / item.Quantity);
        }

        private async Task<decimal> MaxRefundAsync(ReturnRequest request, Order order, CancellationToken cancellationToken)
        {
            var others = await _context.ReturnRequests
                .AsNoTracking()
                .Include(r => r.Items)
                .ThenInclude(i => i.OrderItem)
                .Where(r => r.OrderId == order.Id && r.Id != request.Id && r.Status == ReturnStatus.Refunded)
                .ToListAsync(cancellationToken);

            var refunded = others.Sum(r => r.RefundAmount ?? 0);

            var refundedShipping = others.Sum(r => Math.Max(0, (r.RefundAmount ?? 0) - ItemsValue(r)));

            var remainingShipping = Math.Max(0, order.ShippingCost - refundedShipping);

            return Math.Max(0, Math.Min(ItemsValue(request) + remainingShipping, order.Total - refunded));
        }
    }
}