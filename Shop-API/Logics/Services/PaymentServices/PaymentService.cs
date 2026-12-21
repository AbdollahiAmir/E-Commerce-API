using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Shop_API.DTOs.OrderDTOs;
using Shop_API.Data;
using Shop_API.Exceptions;
using Shop_API.Logics.Helpers.OrderHelpers;
using Shop_API.Logics.IServices.IOrderServices;
using Shop_API.Logics.IServices.IPaymentServices;
using Shop_API.Models.OrderModels;
using Shop_API.Models.PaymentModels;
using Shop_API.Options;

namespace Shop_API.Logics.Services.PaymentServices
{
    public class PaymentService : IPaymentService
    {
        private const int BatchSize = 50;
        private const int MaxAttemptsPerOrder = 5;
        private const int MaxRetryMinutes = 60;

        private static readonly TimeSpan MaxPaymentCheckAge = TimeSpan.FromHours(72);

        private static readonly TimeSpan MaxGatewayWait = TimeSpan.FromHours(24);

        private static readonly TimeSpan MinPaymentAgeToFail = TimeSpan.FromMinutes(30);

        private readonly AppDbContext _context;
        private readonly IPaymentGateway _gateway;
        private readonly IOrderService _orderService;
        private readonly ZarinpalOptions _options;
        private readonly ILogger<PaymentService> _logger;

        public PaymentService(AppDbContext context, IPaymentGateway gateway, IOrderService orderService, IOptions<ZarinpalOptions> options, ILogger<PaymentService> logger)
        {
            _context = context;
            _gateway = gateway;
            _orderService = orderService;
            _options = options.Value;
            _logger = logger;
        }

        public async Task<StartPaymentDto> StartAsync(int userId, int orderId, CancellationToken cancellationToken = default)
        {
            var order = await _context.Orders
                .AsNoTracking()
                .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId, cancellationToken)
                ?? throw new NotFoundException("سفارش مورد نظر یافت نشد.");

            if (order.Status != OrderStatus.PendingPayment || order.ExpiresAt <= DateTime.UtcNow)
            {
                throw new ConflictException("این سفارش در انتظار پرداخت نیست یا مهلت آن تمام شده است.");
            }

            if (order.Total == 0)
            {
                await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

                var free = await _context.LockOrderAsync(orderId, cancellationToken);

                if (free.Status != OrderStatus.PendingPayment)
                {
                    throw new ConflictException("وضعیت سفارش تغییر کرده است.");
                }

                var paidAt = DateTime.UtcNow;

                free.SetStatus(OrderStatus.Paid, userId, paidAt, "سفارش بدون مبلغ");
                free.PaidAt = paidAt;
                free.CompleteIfDigital(paidAt);

                await _context.SaveChangesAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                return new StartPaymentDto();
            }

            if (await TrySettlePendingPaymentsAsync(order.Id, cancellationToken))
            {
                return new StartPaymentDto();
            }

            if (await _context.Payments.CountAsync(p => p.OrderId == order.Id, cancellationToken) >= MaxAttemptsPerOrder)
            {
                throw new ConflictException("تعداد تلاش‌های پرداخت این سفارش به حد مجاز رسیده است.");
            }

            var amount = (long)Math.Ceiling(order.Total);

            var started = await _gateway.StartAsync(amount, order.Id, order.ReceiverPhone, cancellationToken);

            _context.Payments.Add(new Payment
            {
                OrderId = order.Id,
                Authority = started.Authority,
                Amount = amount,
                Status = PaymentStatus.Pending,
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync(cancellationToken);

            return new StartPaymentDto { PaymentUrl = started.PaymentUrl };
        }

        private async Task<bool> TrySettlePendingPaymentsAsync(int orderId, CancellationToken cancellationToken)
        {
            var pending = await _context.Payments
                .AsNoTracking()
                .Where(p => p.OrderId == orderId && p.Status == PaymentStatus.Pending)
                .OrderByDescending(p => p.Id)
                .ToListAsync(cancellationToken);

            foreach (var payment in pending)
            {
                var verified = await _gateway.VerifyAsync(payment.Authority, payment.Amount, CancellationToken.None);

                if (!verified.IsPaid)
                {
                    continue;
                }

                var status = await SettleAsync(orderId, payment.Id, verified, CancellationToken.None);

                if (status != PaymentStatus.Succeeded)
                {
                    throw new ConflictException("وضعیت سفارش تغییر کرده است.");
                }

                return true;
            }

            return false;
        }

        public async Task<PaymentResultDto> HandleCallbackAsync(string authority, CancellationToken cancellationToken = default)
        {
            var payment = await _context.Payments
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Authority == authority, cancellationToken)
                ?? throw new NotFoundException("تراکنش مورد نظر یافت نشد.");

            if (payment.Status is PaymentStatus.Succeeded or PaymentStatus.RefundRequired or PaymentStatus.Refunded)
            {
                return Result(payment.OrderId, payment.Status, payment.RefId);
            }

            try
            {
                var verified = await _gateway.VerifyAsync(payment.Authority, payment.Amount, CancellationToken.None);

                if (!verified.IsPaid)
                {
                    await MarkFailedAsync(payment.Id, CancellationToken.None);

                    return Result(payment.OrderId, PaymentStatus.Failed, null);
                }

                var status = await SettleAsync(payment.OrderId, payment.Id, verified, CancellationToken.None);

                return Result(payment.OrderId, status, verified.RefId);
            }
            catch (PaymentGatewayException)
            {
                return Result(payment.OrderId, PaymentStatus.Pending, null);
            }
        }

        public async Task ProcessExpiredOrdersAsync(CancellationToken cancellationToken = default)
        {
            await CheckPendingPaymentsAsync(cancellationToken);

            await ExpireOrdersAsync(cancellationToken);
        }

        private async Task CheckPendingPaymentsAsync(CancellationToken cancellationToken)
        {
            var now = DateTime.UtcNow;
            var oldest = now - MaxPaymentCheckAge;

            var payments = await _context.Payments
                .AsNoTracking()
                .Where(p => p.Status == PaymentStatus.Pending && p.NextCheckAt <= now && p.CreatedAt > oldest
                    && (p.Order.Status != OrderStatus.PendingPayment || p.Order.ExpiresAt <= now))
                .OrderBy(p => p.NextCheckAt)
                .Take(BatchSize)
                .ToListAsync(cancellationToken);

            foreach (var payment in payments)
            {
                try
                {
                    var next = DateTime.UtcNow.AddMinutes(Math.Min(MaxRetryMinutes, 1 << Math.Min(payment.CheckCount, 6)));

                    await _context.Payments
                        .Where(p => p.Id == payment.Id)
                        .ExecuteUpdateAsync(setters => setters
                            .SetProperty(p => p.NextCheckAt, next)
                            .SetProperty(p => p.CheckCount, p => p.CheckCount + 1), cancellationToken);

                    var verified = await _gateway.VerifyAsync(payment.Authority, payment.Amount, cancellationToken);

                    if (verified.IsPaid)
                    {
                        await SettleAsync(payment.OrderId, payment.Id, verified, CancellationToken.None);
                    }
                    else if (payment.CreatedAt <= DateTime.UtcNow - MinPaymentAgeToFail)
                    {
                        await MarkFailedAsync(payment.Id, cancellationToken);
                    }
                }
                catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
                {
                    _logger.LogError(exception, "بررسی پرداخت {PaymentId} ناموفق بود.", payment.Id);
                }
                finally
                {
                    _context.ChangeTracker.Clear();
                }
            }
        }

        private async Task ExpireOrdersAsync(CancellationToken cancellationToken)
        {
            var now = DateTime.UtcNow;
            var giveUp = now - MaxGatewayWait;

            var orderIds = await _context.Orders
                .AsNoTracking()
                .Where(o => o.Status == OrderStatus.PendingPayment && o.ExpiresAt <= now
                    && (o.ExpiresAt <= giveUp || !o.Payments.Any(p => p.Status == PaymentStatus.Pending)))
                .OrderBy(o => o.ExpiresAt)
                .Select(o => o.Id)
                .Take(BatchSize)
                .ToListAsync(cancellationToken);

            foreach (var orderId in orderIds)
            {
                try
                {
                    await _orderService.ExpireAsync(orderId, cancellationToken);
                }
                catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
                {
                    _logger.LogError(exception, "پردازش انقضای سفارش {OrderId} ناموفق بود.", orderId);
                }
                finally
                {
                    _context.ChangeTracker.Clear();
                }
            }
        }

        private Task MarkFailedAsync(int paymentId, CancellationToken cancellationToken)
        {
            return _context.Payments
                .Where(p => p.Id == paymentId && p.Status == PaymentStatus.Pending)
                .ExecuteUpdateAsync(setters => setters.SetProperty(p => p.Status, PaymentStatus.Failed), cancellationToken);
        }

        private async Task<PaymentStatus> SettleAsync(int orderId, int paymentId, GatewayVerifyResult verified, CancellationToken cancellationToken)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            var order = await _context.LockOrderAsync(orderId, cancellationToken);

            var payment = await _context.Payments.FirstAsync(p => p.Id == paymentId, cancellationToken);

            await _context.Entry(payment).ReloadAsync(cancellationToken);

            if (payment.Status is PaymentStatus.Succeeded or PaymentStatus.RefundRequired or PaymentStatus.Refunded)
            {
                return payment.Status;
            }

            var now = DateTime.UtcNow;

            payment.RefId = verified.RefId;
            payment.CardPan = verified.CardPan;
            payment.VerifiedAt = now;

            if (order.Status == OrderStatus.PendingPayment)
            {
                order.SetStatus(OrderStatus.Paid, null, now, "پرداخت آنلاین");
                order.PaidAt = now;
                order.CompleteIfDigital(now);

                payment.Status = PaymentStatus.Succeeded;
            }
            else
            {
                payment.Status = PaymentStatus.RefundRequired;

                _logger.LogWarning("پرداخت {PaymentId} برای سفارش {OrderId} باید برگشت داده شود.", paymentId, orderId);
            }

            await _context.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return payment.Status;
        }

        private static PaymentResultDto Result(int orderId, PaymentStatus status, long? refId)
        {
            return new PaymentResultDto
            {
                OrderId = orderId,
                RefId = refId,
                Result = status switch
                {
                    PaymentStatus.Succeeded => "paid",
                    PaymentStatus.Failed => "failed",
                    PaymentStatus.Pending => "pending",
                    _ => "refund_required"
                }
            };
        }
    }
}