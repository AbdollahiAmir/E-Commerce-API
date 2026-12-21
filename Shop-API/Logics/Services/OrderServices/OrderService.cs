using Microsoft.EntityFrameworkCore;
using Shop_API.Constants;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.DTOs.OrderDTOs;
using Shop_API.Data;
using Shop_API.Exceptions;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.OrderHelpers;
using Shop_API.Logics.Helpers.ProductHelpers;
using Shop_API.Logics.IServices.IDiscountServices;
using Shop_API.Logics.IServices.IOrderServices;
using Shop_API.Logics.IServices.ISettingServices;
using Shop_API.Logics.Services.CartServices;
using Shop_API.Models.AttributeModels;
using Shop_API.Models.CartModels;
using Shop_API.Models.OrderModels;
using Shop_API.Models.PaymentModels;
using Shop_API.Models.ProductModels;
using Shop_API.Models.ShippingModels;
using Shop_API.Models.VariantModels;

namespace Shop_API.Logics.Services.OrderServices
{
    public class OrderService : IOrderService
    {
        private const string NotFoundMessage = "سفارش مورد نظر یافت نشد.";

        private readonly AppDbContext _context;
        private readonly ISettingService _settings;
        private readonly IDiscountService _discounts;

        public OrderService(AppDbContext context, ISettingService settings, IDiscountService discounts)
        {
            _context = context;
            _settings = settings;
            _discounts = discounts;
        }

        private async Task RestoreCartAsync(int userId, int orderId, CancellationToken cancellationToken)
        {
            var items = await _context.OrderItems
                .AsNoTracking()
                .Where(i => i.OrderId == orderId && i.ProductVariant != null && i.ProductVariant.IsActive && i.ProductVariant.Product.IsActive)
                .OrderBy(i => i.Id)
                .Select(i => new { VariantId = i.ProductVariantId!.Value, i.Quantity })
                .ToListAsync(cancellationToken);

            var cart = await _context.CartItems
                .Where(c => c.UserId == userId)
                .ToDictionaryAsync(c => c.ProductVariantId, cancellationToken);

            var count = cart.Count;

            foreach (var item in items)
            {
                if (cart.TryGetValue(item.VariantId, out var existing))
                {
                    existing.Quantity = Math.Max(existing.Quantity, item.Quantity);
                }
                else if (count < CartService.MaxItems)
                {
                    _context.CartItems.Add(new CartItem { UserId = userId, ProductVariantId = item.VariantId, Quantity = item.Quantity });

                    count++;
                }
            }

            await _context.SaveChangesAsync(cancellationToken);
        }

        private Task<List<int>> GetDownloadableIdsAsync(List<int> variantIds, CancellationToken cancellationToken)
        {
            return _context.ProductVariants
                .AsNoTracking()
                .Where(v => variantIds.Contains(v.Id) && v.Product.Type == ProductType.Downloadable)
                .Select(v => v.Id)
                .ToListAsync(cancellationToken);
        }

        private async Task<Address> GetDeliverableAddressAsync(int userId, int? addressId, CancellationToken cancellationToken)
        {
            if (addressId == null)
            {
                throw new ArgumentException("برای ارسال کالا، انتخاب نشانی الزامی است.");
            }

            var address = await _context.Addresses
                .AsNoTracking()
                .Include(a => a.City)
                .ThenInclude(c => c.Province)
                .FirstOrDefaultAsync(a => a.Id == addressId && a.UserId == userId, cancellationToken)
                ?? throw new ArgumentException("نشانی انتخاب‌شده یافت نشد.");

            if (!address.City.IsActive || !address.City.Province.IsActive)
            {
                throw new ConflictException("در حال حاضر به شهر این نشانی ارسال نداریم.");
            }

            return address;
        }

        private async Task<List<CartItem>> GetCartAsync(int userId, CancellationToken cancellationToken)
        {
            var items = await _context.CartItems
                .AsNoTracking()
                .Where(c => c.UserId == userId)
                .OrderBy(c => c.ProductVariantId)
                .ToListAsync(cancellationToken);

            if (items.Count == 0)
            {
                throw new ArgumentException("سبد خرید شما خالی است.");
            }

            return items;
        }

        public async Task<CheckoutPreviewDto> PreviewAsync(int userId, int? addressId, string? discountCode, CancellationToken cancellationToken = default)
        {
            var cart = await GetCartAsync(userId, cancellationToken);

            var variants = await _context.LoadVariantSnapshotsAsync(cart.Select(c => c.ProductVariantId).ToList(), cancellationToken);

            var isDigitalOnly = cart.All(c => variants.TryGetValue(c.ProductVariantId, out var v) && v.IsDownloadable);

            var shippingCost = isDigitalOnly
                ? 0m
                : (await GetDeliverableAddressAsync(userId, addressId, cancellationToken)).City.ShippingCost;

            var itemsTotal = 0m;

            var lines = new List<DiscountLine>();

            foreach (var item in cart)
            {
                if (!variants.TryGetValue(item.ProductVariantId, out var variant) || !variant.IsSellable || variant.Stock < item.Quantity)
                {
                    throw new ConflictException("بعضی از اقلام سبد خرید در دسترس نیستند. سبد را بررسی کنید.");
                }

                itemsTotal += variant.Price * item.Quantity;

                lines.Add(new DiscountLine(variant.Id, variant.ProductId, variant.Price, item.Quantity));
            }

            var discount = await _discounts.ApplyAsync(userId, discountCode, lines, false, cancellationToken);

            var discountAmount = discount?.Amount ?? 0m;

            return new CheckoutPreviewDto
            {
                ItemsTotal = itemsTotal,
                DiscountCode = discount?.Code,
                DiscountAmount = discountAmount,
                ShippingCost = shippingCost,
                Total = itemsTotal - discountAmount + shippingCost
            };
        }

        public async Task<OrderDto> CreateAsync(int userId, CreateOrderDto dto, CancellationToken cancellationToken = default)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            await _context.LockUserRowAsync(userId, cancellationToken);

            var now = DateTime.UtcNow;

            var paymentWindow = await _settings.GetValueAsync(SettingKeys.PaymentWindowMinutes, cancellationToken);

            var pending = await _context.Orders.CountAsync(o => o.UserId == userId && o.Status == OrderStatus.PendingPayment, cancellationToken);

            var maxPending = await _settings.GetValueAsync(SettingKeys.MaxPendingOrdersPerUser, cancellationToken);

            if (pending >= maxPending)
            {
                throw new ConflictException("چند سفارش پرداخت‌نشده دارید. ابتدا آن‌ها را پرداخت یا لغو کنید.");
            }

            var cart = await GetCartAsync(userId, cancellationToken);

            var downloadableIds = await GetDownloadableIdsAsync(cart.Select(c => c.ProductVariantId).ToList(), cancellationToken);

            var isDigitalOnly = cart.All(c => downloadableIds.Contains(c.ProductVariantId));

            var downloadableProductIds = await _context.ProductVariants
                .Where(v => downloadableIds.Contains(v.Id))
                .Select(v => v.ProductId)
                .OrderBy(id => id)
                .ToListAsync(cancellationToken);

            foreach (var productId in downloadableProductIds)
            {
                await _context.LockProductAsync(productId, cancellationToken);
            }

            var address = isDigitalOnly ? null : await GetDeliverableAddressAsync(userId, dto.AddressId, cancellationToken);

            foreach (var item in cart.Where(c => !downloadableIds.Contains(c.ProductVariantId)))
            {
                var quantity = item.Quantity;

                var reserved = await _context.ProductVariants
                    .Where(v => v.Id == item.ProductVariantId && v.IsActive && v.Product.IsActive && v.StockQuantity >= quantity)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(v => v.StockQuantity, v => v.StockQuantity - quantity), cancellationToken);

                if (reserved == 0)
                {
                    throw new ConflictException("بعضی از اقلام سبد خرید دیگر موجود نیستند. سبد را بررسی کنید.");
                }
            }

            var variants = await _context.LoadVariantSnapshotsAsync(cart.Select(c => c.ProductVariantId).ToList(), cancellationToken);

            if (cart.Any(c => downloadableIds.Contains(c.ProductVariantId)
                && (c.Quantity != 1 || !variants.TryGetValue(c.ProductVariantId, out var v) || !v.IsSellable)))
            {
                throw new ConflictException("بعضی از محصولات دانلودی سبد خرید در دسترس نیستند. سبد را بررسی کنید.");
            }

            var buyer = await _context.Users
                .AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => new { u.FullName, u.PhoneNumber })
                .FirstAsync(cancellationToken);

            var order = new Order
            {
                UserId = userId,
                Status = OrderStatus.PendingPayment,
                IsDigitalOnly = isDigitalOnly,
                ReceiverName = address?.ReceiverName ?? (buyer.FullName.Length > 100 ? buyer.FullName[..100] : buyer.FullName),
                ReceiverPhone = address?.ReceiverPhone ?? buyer.PhoneNumber ?? string.Empty,
                ProvinceName = address?.City.Province.Name ?? string.Empty,
                CityName = address?.City.Name ?? string.Empty,
                PostalCode = address?.PostalCode ?? string.Empty,
                AddressLine = address?.Line ?? string.Empty,
                ShippingCost = address?.City.ShippingCost ?? 0m,
                CreatedAt = now,
                ExpiresAt = now.AddMinutes(paymentWindow)
            };

            foreach (var item in cart)
            {
                var variant = variants[item.ProductVariantId];

                order.Items.Add(new OrderItem
                {
                    ProductVariantId = variant.Id,
                    ProductId = variant.ProductId,
                    ProductName = variant.ProductName,
                    Sku = variant.Sku,
                    VariantTitle = variant.Title,
                    UnitPrice = variant.Price,
                    Quantity = item.Quantity,
                    UnitCost = variant.CostPrice,
                    IsDownloadable = variant.IsDownloadable,
                    DownloadLimit = variant.IsDownloadable ? variant.DownloadLimit : null,
                    DownloadExpiryDays = variant.IsDownloadable ? variant.DownloadExpiryDays : null
                });
            }

            order.ItemsTotal = order.Items.Sum(i => i.UnitPrice * i.Quantity);

            var lines = order.Items
                .Select(i => new DiscountLine(i.ProductVariantId!.Value, i.ProductId, i.UnitPrice, i.Quantity))
                .ToList();

            var discount = await _discounts.ApplyAsync(userId, dto.DiscountCode, lines, true, cancellationToken);

            if (discount != null)
            {
                order.DiscountId = discount.DiscountId;
                order.DiscountCode = discount.Code;
                order.DiscountAmount = discount.Amount;

                foreach (var item in order.Items)
                {
                    item.DiscountAmount = discount.LineAmounts.GetValueOrDefault(item.ProductVariantId!.Value);
                }
            }

            order.Total = order.ItemsTotal - order.DiscountAmount + order.ShippingCost;

            if (order.Total != dto.ExpectedTotal)
            {
                throw new ConflictException("قیمت‌ها یا هزینه‌ی ارسال تغییر کرده است. مبلغ جدید را بررسی و دوباره ثبت کنید.");
            }

            order.AddHistory(null, userId, now);

            _context.Orders.Add(order);

            await _context.SaveChangesAsync(cancellationToken);

            await _context.CartItems.Where(c => c.UserId == userId).ExecuteDeleteAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return await GetByIdAsync(userId, order.Id, cancellationToken);
        }

        private static IQueryable<Order> ApplySearch(IQueryable<Order> query, OrderSearchDto search)
        {
            if (search.From > search.To)
            {
                throw new ArgumentException("تاریخ شروع نباید بعد از تاریخ پایان باشد.");
            }

            if (search.OrderId is int orderId)
            {
                query = query.Where(o => o.Id == orderId);
            }

            if (!string.IsNullOrWhiteSpace(search.ReceiverPhone))
            {
                if (!PhoneNumberHelper.TryNormalize(search.ReceiverPhone, out var phone))
                {
                    throw new ArgumentException("شماره موبایل معتبر نیست.");
                }

                query = query.Where(o => o.ReceiverPhone == phone);
            }

            if (!string.IsNullOrWhiteSpace(search.TrackingCode))
            {
                var code = search.TrackingCode.Trim();

                query = query.Where(o => o.TrackingCode == code);
            }

            if (search.From is DateTimeOffset from)
            {
                var fromUtc = from.UtcDateTime;

                query = query.Where(o => o.CreatedAt >= fromUtc);
            }

            if (search.To is DateTimeOffset to)
            {
                var toUtc = to.UtcDateTime;

                query = query.Where(o => o.CreatedAt <= toUtc);
            }

            return query;
        }

        public async Task<PagedResult<OrderListDto>> GetPagedAsync(int? userId, int page, int pageSize, OrderStatus? status, bool? refundRequired, OrderSearchDto? search, CancellationToken cancellationToken = default)
        {
            var skip = ShopHelpers.ToSkip(page, pageSize);

            var query = _context.Orders.AsNoTracking();

            if (userId.HasValue)
            {
                query = query.Where(o => o.UserId == userId.Value);
            }

            if (status.HasValue)
            {
                query = query.Where(o => o.Status == status.Value);
            }

            if (refundRequired.HasValue)
            {
                query = query.Where(o => o.Payments.Any(p => p.Status == PaymentStatus.RefundRequired) == refundRequired.Value);
            }

            if (search != null)
            {
                query = ApplySearch(query, search);
            }

            var totalCount = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderByDescending(o => o.Id)
                .Skip(skip)
                .Take(pageSize)
                .Select(o => new OrderListDto
                {
                    Id = o.Id,
                    UserId = o.UserId,
                    Status = o.Status,
                    Total = o.Total,
                    ReceiverName = o.ReceiverName,
                    ItemCount = o.Items.Sum(i => i.Quantity),
                    RefundRequired = o.Payments.Any(p => p.Status == PaymentStatus.RefundRequired),
                    CreatedAt = o.CreatedAt
                })
                .ToListAsync(cancellationToken);

            return new PagedResult<OrderListDto>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        public async Task<OrderDto> GetByIdAsync(int? userId, int id, CancellationToken cancellationToken = default)
        {
            var order = await _context.Orders
                .AsNoTracking()
                .Include(o => o.Items)
                .Include(o => o.Payments)
                .FirstOrDefaultAsync(o => o.Id == id && (userId == null || o.UserId == userId), cancellationToken)
                ?? throw new NotFoundException(NotFoundMessage);

            var result = new OrderDto
            {
                Id = order.Id,
                UserId = order.UserId,
                Status = order.Status,
                IsDigitalOnly = order.IsDigitalOnly,
                ItemsTotal = order.ItemsTotal,
                DiscountCode = order.DiscountCode,
                DiscountAmount = order.DiscountAmount,
                ShippingCost = order.ShippingCost,
                Total = order.Total,
                ReceiverName = order.ReceiverName,
                ReceiverPhone = order.ReceiverPhone,
                ProvinceName = order.ProvinceName,
                CityName = order.CityName,
                PostalCode = order.PostalCode,
                AddressLine = order.AddressLine,
                TrackingCode = order.TrackingCode,
                CreatedAt = order.CreatedAt,
                ExpiresAt = order.ExpiresAt,
                PaidAt = order.PaidAt,
                DeliveredAt = order.DeliveredAt,
                ReturnDeadline = order.ReturnDeadline,
                RowVersion = order.RowVersion,
                Items = order.Items.OrderBy(i => i.Id).Select(i => new OrderItemDto
                {
                    Id = i.Id,
                    VariantId = i.ProductVariantId,
                    ProductId = i.ProductId,
                    ProductName = i.ProductName,
                    Sku = i.Sku,
                    VariantTitle = i.VariantTitle,
                    UnitPrice = i.UnitPrice,
                    DiscountAmount = i.DiscountAmount,
                    Quantity = i.Quantity,
                    IsDownloadable = i.IsDownloadable
                }).ToList(),
                Payments = order.Payments.OrderBy(p => p.Id).Select(p => new PaymentDto
                {
                    Id = p.Id,
                    Status = p.Status,
                    Amount = p.Amount,
                    RefId = p.RefId,
                    CardPan = p.CardPan,
                    CreatedAt = p.CreatedAt
                }).ToList()
            };

            if (userId == null)
            {
                await AddAuditAsync(result, order.Payments, cancellationToken);
            }

            return result;
        }

        private async Task AddAuditAsync(OrderDto result, ICollection<Payment> payments, CancellationToken cancellationToken)
        {
            var history = await _context.OrderStatusHistories
                .AsNoTracking()
                .Where(h => h.OrderId == result.Id)
                .OrderBy(h => h.Id)
                .ToListAsync(cancellationToken);

            var userIds = history.Select(h => h.ChangedByUserId)
                .Concat(payments.Select(p => p.RefundedByUserId))
                .OfType<int>()
                .Distinct()
                .ToList();

            var names = await _context.Users
                .AsNoTracking()
                .Where(u => userIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.FullName, cancellationToken);

            result.History = history.Select(h => new OrderStatusHistoryDto
            {
                FromStatus = h.FromStatus,
                ToStatus = h.ToStatus,
                ChangedByUserId = h.ChangedByUserId,
                ChangedByName = h.ChangedByUserId is int changedBy ? names.GetValueOrDefault(changedBy) : null,
                Note = h.Note,
                CreatedAt = h.CreatedAt
            }).ToList();

            foreach (var payment in payments)
            {
                var item = result.Payments.First(p => p.Id == payment.Id);

                item.RefundedByUserId = payment.RefundedByUserId;
                item.RefundedByName = payment.RefundedByUserId is int refundedBy ? names.GetValueOrDefault(refundedBy) : null;
                item.RefundedAt = payment.RefundedAt;
                item.RefundReference = payment.RefundReference;
            }
        }

        public async Task<OrderDto> CancelByCustomerAsync(int userId, int id, CancellationToken cancellationToken = default)
        {
            if (!await _context.Orders.AnyAsync(o => o.Id == id && o.UserId == userId, cancellationToken))
            {
                throw new NotFoundException(NotFoundMessage);
            }

            await using (var transaction = await _context.Database.BeginTransactionAsync(cancellationToken))
            {
                await _context.LockUserRowAsync(userId, cancellationToken);

                var order = await _context.LockOrderAsync(id, cancellationToken);

                if (order.Status != OrderStatus.PendingPayment)
                {
                    throw new ConflictException("فقط سفارش پرداخت‌نشده قابل لغو است.");
                }

                order.SetStatus(OrderStatus.Cancelled, userId, DateTime.UtcNow, "لغو توسط مشتری");

                await _context.SaveChangesAsync(cancellationToken);

                await _context.RestoreStockAsync(id, cancellationToken);

                await RestoreCartAsync(userId, id, cancellationToken);

                await transaction.CommitAsync(cancellationToken);
            }

            return await GetByIdAsync(userId, id, cancellationToken);
        }

        private static bool IsAllowedByAdmin(OrderStatus from, OrderStatus to, bool isDigitalOnly)
        {
            if (isDigitalOnly && from == OrderStatus.Delivered && to == OrderStatus.Cancelled)
            {
                return true;
            }

            return (from, to) switch
            {
                (OrderStatus.PendingPayment, OrderStatus.Cancelled) => true,
                (OrderStatus.Paid, OrderStatus.Processing or OrderStatus.Cancelled) => true,
                (OrderStatus.Processing, OrderStatus.Shipped or OrderStatus.Cancelled) => true,
                (OrderStatus.Shipped, OrderStatus.Delivered) => true,
                _ => false
            };
        }

        public async Task<OrderDto> ChangeStatusAsync(int id, int adminId, EditOrderStatusDto dto, CancellationToken cancellationToken = default)
        {
            var status = dto.Status!.Value;

            await using (var transaction = await _context.Database.BeginTransactionAsync(cancellationToken))
            {
                var order = await _context.LockOrderAsync(id, cancellationToken);

                RowVersionGuard.EnsureCurrent(order.RowVersion, dto.RowVersion);

                if (!IsAllowedByAdmin(order.Status, status, order.IsDigitalOnly))
                {
                    throw new ConflictException($"تغییر وضعیت از {order.Status} به {status} مجاز نیست.");
                }

                var note = string.IsNullOrWhiteSpace(dto.Note) ? null : dto.Note.Trim();

                order.SetStatus(status, adminId, DateTime.UtcNow, note);

                if (status == OrderStatus.Delivered)
                {
                    var days = await _settings.GetValueAsync(SettingKeys.ReturnWindowDays, cancellationToken);

                    var deliveredAt = DateTime.UtcNow;

                    order.DeliveredAt = deliveredAt;
                    order.ReturnDeadline = days > 0 ? deliveredAt.AddDays(days) : null;
                }

                if (!string.IsNullOrWhiteSpace(dto.TrackingCode))
                {
                    order.TrackingCode = dto.TrackingCode.Trim();
                }

                if (status == OrderStatus.Shipped && string.IsNullOrWhiteSpace(order.TrackingCode))
                {
                    throw new ArgumentException("برای ارسال سفارش، کد رهگیری الزامی است.");
                }

                await _context.SaveChangesAsync(cancellationToken);

                if (status == OrderStatus.Cancelled)
                {
                    await _context.RestoreStockAsync(id, cancellationToken);

                    await _context.Payments
                        .Where(p => p.OrderId == id && p.Status == PaymentStatus.Succeeded)
                        .ExecuteUpdateAsync(setters => setters.SetProperty(p => p.Status, PaymentStatus.RefundRequired), cancellationToken);
                }

                await transaction.CommitAsync(cancellationToken);
            }

            return await GetByIdAsync(null, id, cancellationToken);
        }

        public async Task<OrderDto> EditTrackingCodeAsync(int id, int adminId, EditTrackingCodeDto dto, CancellationToken cancellationToken = default)
        {
            await using (var transaction = await _context.Database.BeginTransactionAsync(cancellationToken))
            {
                var order = await _context.LockOrderAsync(id, cancellationToken);

                RowVersionGuard.EnsureCurrent(order.RowVersion, dto.RowVersion);

                if (order.Status != OrderStatus.Shipped)
                {
                    throw new ConflictException("کد رهگیری فقط برای سفارش ارسال‌شده قابل اصلاح است.");
                }

                var code = dto.TrackingCode.Trim();

                if (code != order.TrackingCode)
                {
                    var now = DateTime.UtcNow;

                    order.AddHistory(order.Status, adminId, now, $"تغییر کد رهگیری از «{order.TrackingCode}» به «{code}»");

                    order.TrackingCode = code;
                    order.UpdatedAt = now;
                }

                await _context.SaveChangesAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);
            }

            return await GetByIdAsync(null, id, cancellationToken);
        }

        public async Task<OrderDto> MarkRefundedAsync(int id, int paymentId, int adminId, MarkRefundedDto dto, CancellationToken cancellationToken = default)
        {
            var reference = dto.Reference.Trim();

            var now = DateTime.UtcNow;

            var updated = await _context.Payments
                .Where(p => p.Id == paymentId && p.OrderId == id && p.Status == PaymentStatus.RefundRequired)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(p => p.Status, PaymentStatus.Refunded)
                    .SetProperty(p => p.RefundedByUserId, (int?)adminId)
                    .SetProperty(p => p.RefundedAt, (DateTime?)now)
                    .SetProperty(p => p.RefundReference, reference), cancellationToken);

            if (updated == 0)
            {
                throw new NotFoundException("پرداختی در انتظار بازگشت وجه با این مشخصات یافت نشد.");
            }

            return await GetByIdAsync(null, id, cancellationToken);
        }

        public async Task ExpireAsync(int id, CancellationToken cancellationToken = default)
        {
            var ownerId = await _context.Orders
                .Where(o => o.Id == id)
                .Select(o => (int?)o.UserId)
                .FirstOrDefaultAsync(cancellationToken);

            if (ownerId == null)
            {
                return;
            }

            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            await _context.LockUserRowAsync(ownerId.Value, cancellationToken);

            var order = await _context.LockOrderAsync(id, cancellationToken);

            if (order.Status != OrderStatus.PendingPayment || order.ExpiresAt > DateTime.UtcNow)
            {
                return;
            }

            order.SetStatus(OrderStatus.Expired, null, DateTime.UtcNow, "پایان مهلت پرداخت");

            await _context.SaveChangesAsync(cancellationToken);

            await _context.RestoreStockAsync(id, cancellationToken);

            await RestoreCartAsync(ownerId.Value, id, cancellationToken);

            await transaction.CommitAsync(cancellationToken);
        }
    }
}