using Microsoft.EntityFrameworkCore;
using Shop_API.DTOs.ReportDTOs;
using Shop_API.Data;
using Shop_API.Logics.IServices.IReportServices;
using Shop_API.Models.AttributeModels;
using Shop_API.Models.BrandModels;
using Shop_API.Models.OrderModels;
using Shop_API.Models.PaymentModels;
using Shop_API.Models.ProductModels;
using Shop_API.Models.ReturnModels;
using System.Globalization;

namespace Shop_API.Logics.Services.ReportServices
{
    public class ReportService : IReportService
    {
        private const int OffsetMinutes = 210;
        private const int MaxRangeDays = 1100;
        private const int DefaultRangeDays = 30;
        private const int TopCount = 10;

        private sealed record Period(DateOnly From, DateOnly To, DateTime Start, DateTime End);

        private sealed record ReturnImpact(DateTime RefundedAt, decimal Profit);

        private static readonly PersianCalendar Persian = new();

        private static readonly Dictionary<OrderStatus, string> OrderStatusNames = new()
        {
            [OrderStatus.PendingPayment] = "در انتظار پرداخت",
            [OrderStatus.Paid] = "پرداخت‌شده",
            [OrderStatus.Processing] = "در حال پردازش",
            [OrderStatus.Shipped] = "ارسال‌شده",
            [OrderStatus.Delivered] = "تحویل‌شده",
            [OrderStatus.Cancelled] = "لغوشده",
            [OrderStatus.Expired] = "منقضی"
        };

        private static readonly Dictionary<PaymentStatus, string> PaymentStatusNames = new()
        {
            [PaymentStatus.Pending] = "در انتظار",
            [PaymentStatus.Succeeded] = "موفق",
            [PaymentStatus.Failed] = "ناموفق",
            [PaymentStatus.RefundRequired] = "نیازمند بازگشت وجه",
            [PaymentStatus.Refunded] = "برگشت‌داده‌شده"
        };

        private static readonly Dictionary<ReturnStatus, string> ReturnStatusNames = new()
        {
            [ReturnStatus.Requested] = "درخواست‌شده",
            [ReturnStatus.Approved] = "تأییدشده",
            [ReturnStatus.Rejected] = "ردشده",
            [ReturnStatus.Received] = "دریافت‌شده",
            [ReturnStatus.Refunded] = "بازپرداخت‌شده",
            [ReturnStatus.Cancelled] = "لغوشده"
        };

        private readonly AppDbContext _context;

        public ReportService(AppDbContext context)
        {
            _context = context;
        }

        private static DateTime ToUtc(DateOnly date)
            => date.ToDateTime(TimeOnly.MinValue).AddMinutes(-OffsetMinutes);

        private static Period CreatePeriod(DateOnly from, DateOnly to)
            => new(from, to, ToUtc(from), ToUtc(to.AddDays(1)));

        private static Period Resolve(ReportRangeDto range)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow.AddMinutes(OffsetMinutes));

            var to = range.To ?? today;

            var from = range.From ?? to.AddDays(1 - DefaultRangeDays);

            if (from > to)
            {
                throw new ArgumentException("تاریخ شروع نباید بعد از تاریخ پایان باشد.");
            }

            if (from.Year < 2000 || to.Year > 2100 || to.DayNumber - from.DayNumber >= MaxRangeDays)
            {
                throw new ArgumentException($"بازه‌ی گزارش حداکثر {MaxRangeDays} روز است.");
            }

            return CreatePeriod(from, to);
        }

        private IQueryable<Order> PaidOrders()
            => _context.Orders.AsNoTracking().Where(o => o.PaidAt != null && o.Status != OrderStatus.Cancelled);

        private IQueryable<Order> Sales(Period period)
            => PaidOrders().Where(o => o.PaidAt >= period.Start && o.PaidAt < period.End);

        private IQueryable<OrderItem> SoldItems(Period period)
            => _context.OrderItems.AsNoTracking().Where(i => i.Order.PaidAt != null
                && i.Order.Status != OrderStatus.Cancelled
                && i.Order.PaidAt >= period.Start
                && i.Order.PaidAt < period.End);

        private async Task<List<(DateTime At, decimal Amount)>> LoadRefundsAsync(Period period, CancellationToken cancellationToken)
        {
            var rows = await _context.ReturnRequests
                .AsNoTracking()
                .Where(r => r.Status == ReturnStatus.Refunded && r.RefundedAt >= period.Start && r.RefundedAt < period.End)
                .Select(r => new { At = r.RefundedAt!.Value, Amount = r.RefundAmount ?? 0m })
                .ToListAsync(cancellationToken);

            return rows.Select(r => (r.At, r.Amount)).ToList();
        }

        private async Task<List<ReturnImpact>> LoadReturnImpactsAsync(Period period, CancellationToken cancellationToken)
        {
            var rows = await _context.ReturnItems
                .AsNoTracking()
                .Where(i => i.ReturnRequest.Status == ReturnStatus.Refunded
                    && i.ReturnRequest.RefundedAt >= period.Start
                    && i.ReturnRequest.RefundedAt < period.End
                    && i.OrderItem.UnitCost != null)
                .Select(i => new
                {
                    At = i.ReturnRequest.RefundedAt!.Value,
                    i.Quantity,
                    i.Restocked,
                    i.OrderItem.UnitPrice,
                    SoldQuantity = i.OrderItem.Quantity,
                    i.OrderItem.DiscountAmount,
                    Cost = i.OrderItem.UnitCost!.Value
                })
                .ToListAsync(cancellationToken);

            return rows.Select(r =>
            {
                var value = Math.Floor((r.UnitPrice * r.SoldQuantity - r.DiscountAmount) * r.Quantity / r.SoldQuantity);

                return new ReturnImpact(r.At, value - (r.Restocked ? r.Cost * r.Quantity : 0));
            }).ToList();
        }

        private async Task<int> CountNewCustomersAsync(Period period, CancellationToken cancellationToken)
        {
            return await PaidOrders()
                .GroupBy(o => o.UserId)
                .Select(g => new { First = g.Min(o => o.PaidAt) })
                .CountAsync(x => x.First >= period.Start && x.First < period.End, cancellationToken);
        }

        private async Task<SummaryValuesDto> BuildSummaryAsync(Period period, CancellationToken cancellationToken)
        {
            var orders = await Sales(period)
                .GroupBy(o => 1)
                .Select(g => new
                {
                    Count = g.Count(),
                    Total = g.Sum(o => o.Total),
                    Discounts = g.Sum(o => o.DiscountAmount),
                    Shipping = g.Sum(o => o.ShippingCost)
                })
                .FirstOrDefaultAsync(cancellationToken);

            var items = await SoldItems(period)
                .GroupBy(i => 1)
                .Select(g => new
                {
                    Quantity = g.Sum(i => i.Quantity),
                    Revenue = g.Sum(i => i.UnitPrice * i.Quantity - i.DiscountAmount),
                    CostedRevenue = g.Sum(i => i.UnitCost != null ? i.UnitPrice * i.Quantity - i.DiscountAmount : 0m),
                    Cost = g.Sum(i => i.UnitCost != null ? i.UnitCost.Value * i.Quantity : 0m)
                })
                .FirstOrDefaultAsync(cancellationToken);

            var refunds = (await LoadRefundsAsync(period, cancellationToken)).Sum(r => r.Amount);

            var impact = (await LoadReturnImpactsAsync(period, cancellationToken)).Sum(r => r.Profit);

            var count = orders?.Count ?? 0;

            var sales = orders?.Total ?? 0;

            return new SummaryValuesDto
            {
                Sales = sales,
                Refunds = refunds,
                NetSales = sales - refunds,
                Orders = count,
                AverageOrderValue = count == 0 ? 0 : Math.Round(sales / count, 0),
                ItemsSold = items?.Quantity ?? 0,
                Discounts = orders?.Discounts ?? 0,
                Shipping = orders?.Shipping ?? 0,
                GrossProfit = (items?.CostedRevenue ?? 0) - (items?.Cost ?? 0) - impact,
                CostCoveragePercent = items == null || items.Revenue == 0 ? 0 : Math.Round(items.CostedRevenue * 100 / items.Revenue, 1),
                NewCustomers = await CountNewCustomersAsync(period, cancellationToken)
            };
        }

        public async Task<SummaryReportDto> GetSummaryAsync(ReportRangeDto range, CancellationToken cancellationToken = default)
        {
            var period = Resolve(range);

            var length = period.To.DayNumber - period.From.DayNumber + 1;

            var previous = CreatePeriod(period.From.AddDays(-length), period.From.AddDays(-1));

            return new SummaryReportDto
            {
                From = period.From,
                To = period.To,
                Current = await BuildSummaryAsync(period, cancellationToken),
                Previous = await BuildSummaryAsync(previous, cancellationToken)
            };
        }

        private static DateOnly BucketOf(DateOnly date, string interval)
        {
            if (interval == "week")
            {
                return date.AddDays(-(((int)date.DayOfWeek + 1) % 7));
            }

            if (interval == "month")
            {
                var value = date.ToDateTime(TimeOnly.MinValue);

                return DateOnly.FromDateTime(Persian.ToDateTime(Persian.GetYear(value), Persian.GetMonth(value), 1, 0, 0, 0, 0));
            }

            return date;
        }

        private static string LabelOf(DateOnly date, string interval)
        {
            var value = date.ToDateTime(TimeOnly.MinValue);

            var month = $"{Persian.GetYear(value)}/{Persian.GetMonth(value):00}";

            return interval == "month" ? month : $"{month}/{Persian.GetDayOfMonth(value):00}";
        }

        public async Task<IReadOnlyList<SalesPointDto>> GetSalesTrendAsync(ReportRangeDto range, string interval, CancellationToken cancellationToken = default)
        {
            if (interval is not ("day" or "week" or "month"))
            {
                throw new ArgumentException("بازه‌ی نمودار باید day، week یا month باشد.");
            }

            var period = Resolve(range);

            var points = new SortedDictionary<DateOnly, SalesPointDto>();

            for (var date = period.From; date <= period.To; date = date.AddDays(1))
            {
                var start = BucketOf(date, interval);

                if (!points.ContainsKey(start))
                {
                    points[start] = new SalesPointDto { Start = start, Label = LabelOf(start, interval) };
                }
            }

            SalesPointDto PointOf(DateTime local) => points[BucketOf(DateOnly.FromDateTime(local), interval)];

            var orders = await Sales(period)
                .GroupBy(o => o.PaidAt!.Value.AddMinutes(OffsetMinutes).Date)
                .Select(g => new
                {
                    Day = g.Key,
                    Count = g.Count(),
                    Total = g.Sum(o => o.Total),
                    Discounts = g.Sum(o => o.DiscountAmount),
                    Shipping = g.Sum(o => o.ShippingCost)
                })
                .ToListAsync(cancellationToken);

            foreach (var row in orders)
            {
                var point = PointOf(row.Day);

                point.Orders += row.Count;
                point.Sales += row.Total;
                point.Discounts += row.Discounts;
                point.Shipping += row.Shipping;
            }

            var items = await SoldItems(period)
                .GroupBy(i => i.Order.PaidAt!.Value.AddMinutes(OffsetMinutes).Date)
                .Select(g => new
                {
                    Day = g.Key,
                    Quantity = g.Sum(i => i.Quantity),
                    Profit = g.Sum(i => i.UnitCost != null ? i.UnitPrice * i.Quantity - i.DiscountAmount - i.UnitCost.Value * i.Quantity : 0m)
                })
                .ToListAsync(cancellationToken);

            foreach (var row in items)
            {
                var point = PointOf(row.Day);

                point.ItemsSold += row.Quantity;
                point.GrossProfit += row.Profit;
            }

            foreach (var (at, amount) in await LoadRefundsAsync(period, cancellationToken))
            {
                PointOf(at.AddMinutes(OffsetMinutes)).Refunds += amount;
            }

            foreach (var row in await LoadReturnImpactsAsync(period, cancellationToken))
            {
                PointOf(row.RefundedAt.AddMinutes(OffsetMinutes)).GrossProfit -= row.Profit;
            }

            return points.Values.ToList();
        }

        private IQueryable<TopProductDto> ProductSales(Period period)
        {
            return SoldItems(period)
                .GroupBy(i => i.ProductId)
                .Select(g => new TopProductDto
                {
                    ProductId = g.Key,
                    ProductName = g.Max(i => i.ProductName)!,
                    Quantity = g.Sum(i => i.Quantity),
                    Revenue = g.Sum(i => i.UnitPrice * i.Quantity - i.DiscountAmount),
                    Profit = g.Sum(i => i.UnitCost != null ? i.UnitPrice * i.Quantity - i.DiscountAmount - i.UnitCost.Value * i.Quantity : 0m)
                });
        }

        public async Task<IReadOnlyList<TopProductDto>> GetTopProductsAsync(ReportRangeDto range, string sortBy, int limit, CancellationToken cancellationToken = default)
        {
            if (limit is < 1 or > 50)
            {
                throw new ArgumentException("تعداد باید بین ۱ تا ۵۰ باشد.");
            }

            var rows = await ProductSales(Resolve(range)).ToListAsync(cancellationToken);

            var ordered = sortBy switch
            {
                "quantity" => rows.OrderByDescending(r => r.Quantity),
                "revenue" => rows.OrderByDescending(r => r.Revenue),
                "profit" => rows.OrderByDescending(r => r.Profit),
                _ => throw new ArgumentException("مرتب‌سازی باید quantity، revenue یا profit باشد.")
            };

            return ordered.ThenBy(r => r.ProductId).Take(limit).ToList();
        }

        public async Task<IReadOnlyList<ChartItemDto>> GetSalesBreakdownAsync(ReportRangeDto range, string by, CancellationToken cancellationToken = default)
        {
            if (by is not ("category" or "brand" or "type"))
            {
                throw new ArgumentException("دسته‌بندی گزارش باید category، brand یا type باشد.");
            }

            var rows = await ProductSales(Resolve(range)).ToListAsync(cancellationToken);

            var ids = rows.Select(r => r.ProductId).ToList();

            var products = await _context.Products
                .AsNoTracking()
                .Where(p => ids.Contains(p.Id))
                .Select(p => new
                {
                    p.Id,
                    p.Type,
                    p.BrandId,
                    BrandName = p.Brand != null ? p.Brand.Name : null,
                    Categories = p.Categories.Select(c => new { c.Id, c.Name }).ToList()
                })
                .ToDictionaryAsync(p => p.Id, cancellationToken);

            var entries = new List<(string Key, string Label, int Count, decimal Value)>();

            foreach (var row in rows)
            {
                if (!products.TryGetValue(row.ProductId, out var product))
                {
                    entries.Add(("deleted", "محصول حذف‌شده", row.Quantity, row.Revenue));
                }
                else if (by == "brand")
                {
                    entries.Add((product.BrandId?.ToString() ?? "none", product.BrandName ?? "بدون برند", row.Quantity, row.Revenue));
                }
                else if (by == "type")
                {
                    var label = product.Type switch
                    {
                        ProductType.Simple => "ساده",
                        ProductType.Downloadable => "دانلودی",
                        _ => "متغیر"
                    };

                    entries.Add((product.Type.ToString(), label, row.Quantity, row.Revenue));
                }
                else
                {
                    entries.AddRange(product.Categories.Select(c => (c.Id.ToString(), c.Name, row.Quantity, row.Revenue)));
                }
            }

            return entries
                .GroupBy(e => e.Key)
                .Select(g => new ChartItemDto
                {
                    Key = g.Key,
                    Label = g.First().Label,
                    Count = g.Sum(e => e.Count),
                    Value = g.Sum(e => e.Value)
                })
                .OrderByDescending(x => x.Value)
                .ToList();
        }

        public async Task<InventoryReportDto> GetInventoryAsync(int threshold, CancellationToken cancellationToken = default)
        {
            if (threshold is < 1 or > 10000)
            {
                throw new ArgumentException("آستانه‌ی موجودی کم باید بین ۱ تا ۱۰۰۰۰ باشد.");
            }

            var rows = await _context.ProductVariants
                .AsNoTracking()
                .Where(v => v.IsActive && v.Product.IsActive && v.Product.Type != ProductType.Downloadable)
                .Select(v => new { v.Id, v.ProductId, ProductName = v.Product.Name, v.SKU, v.StockQuantity, v.Price, v.CostPrice })
                .ToListAsync(cancellationToken);

            return new InventoryReportDto
            {
                InStock = rows.Count(r => r.StockQuantity > threshold),
                LowStock = rows.Count(r => r.StockQuantity > 0 && r.StockQuantity <= threshold),
                OutOfStock = rows.Count(r => r.StockQuantity == 0),
                StockValueAtPrice = rows.Sum(r => r.Price * r.StockQuantity),
                StockValueAtCost = rows.Sum(r => (r.CostPrice ?? 0) * r.StockQuantity),
                ItemsWithoutCost = rows.Count(r => r.CostPrice == null),
                LowStockItems = rows
                    .Where(r => r.StockQuantity <= threshold)
                    .OrderBy(r => r.StockQuantity)
                    .ThenBy(r => r.Id)
                    .Take(50)
                    .Select(r => new LowStockItemDto
                    {
                        VariantId = r.Id,
                        ProductId = r.ProductId,
                        ProductName = r.ProductName,
                        Sku = r.SKU,
                        Stock = r.StockQuantity
                    })
                    .ToList()
            };
        }

        private static List<ChartItemDto> ToPlaceChart(IEnumerable<(string Name, int Count, decimal Value)> rows)
            => rows.OrderByDescending(r => r.Value)
                .Select(r => new ChartItemDto { Key = r.Name, Label = r.Name, Count = r.Count, Value = r.Value })
                .ToList();

        public async Task<CustomerReportDto> GetCustomersAsync(ReportRangeDto range, CancellationToken cancellationToken = default)
        {
            var period = Resolve(range);

            var buyers = await Sales(period)
                .GroupBy(o => o.UserId)
                .Select(g => new { UserId = g.Key, Count = g.Count(), Total = g.Sum(o => o.Total) })
                .ToListAsync(cancellationToken);

            var top = buyers.OrderByDescending(b => b.Total).Take(TopCount).ToList();

            var topIds = top.Select(b => b.UserId).ToList();

            var names = await _context.Users
                .AsNoTracking()
                .Where(u => topIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.FullName, cancellationToken);

            var shipped = Sales(period).Where(o => !o.IsDigitalOnly);

            var provinces = await shipped
                .GroupBy(o => o.ProvinceName)
                .Select(g => new { Name = g.Key, Count = g.Count(), Total = g.Sum(o => o.Total) })
                .ToListAsync(cancellationToken);

            var cities = await shipped
                .GroupBy(o => new { o.ProvinceName, o.CityName })
                .Select(g => new { g.Key.ProvinceName, g.Key.CityName, Count = g.Count(), Total = g.Sum(o => o.Total) })
                .ToListAsync(cancellationToken);

            var newCustomers = await CountNewCustomersAsync(period, cancellationToken);

            return new CustomerReportDto
            {
                Buyers = buyers.Count,
                NewCustomers = newCustomers,
                ReturningCustomers = Math.Max(0, buyers.Count - newCustomers),
                TopCustomers = top.Select(b => new ChartItemDto
                {
                    Key = b.UserId.ToString(),
                    Label = names.GetValueOrDefault(b.UserId) ?? b.UserId.ToString(),
                    Count = b.Count,
                    Value = b.Total
                }).ToList(),
                Provinces = ToPlaceChart(provinces.Select(p => (p.Name, p.Count, p.Total))),
                Cities = ToPlaceChart(cities.Select(c => ($"{c.CityName} ({c.ProvinceName})", c.Count, c.Total))).Take(TopCount).ToList()
            };
        }

        public async Task<IReadOnlyList<ChartItemDto>> GetDiscountsAsync(ReportRangeDto range, CancellationToken cancellationToken = default)
        {
            var rows = await Sales(Resolve(range))
                .Where(o => o.DiscountCode != null)
                .GroupBy(o => o.DiscountCode!)
                .Select(g => new { Code = g.Key, Count = g.Count(), Amount = g.Sum(o => o.DiscountAmount) })
                .ToListAsync(cancellationToken);

            return rows
                .OrderByDescending(r => r.Count)
                .Select(r => new ChartItemDto { Key = r.Code, Label = r.Code, Count = r.Count, Value = r.Amount })
                .ToList();
        }

        public async Task<OperationsReportDto> GetOperationsAsync(ReportRangeDto range, CancellationToken cancellationToken = default)
        {
            var period = Resolve(range);

            var orders = await _context.Orders
                .AsNoTracking()
                .Where(o => o.CreatedAt >= period.Start && o.CreatedAt < period.End)
                .GroupBy(o => o.Status)
                .Select(g => new { Status = g.Key, Count = g.Count(), Total = g.Sum(o => o.Total) })
                .ToListAsync(cancellationToken);

            var payments = await _context.Payments
                .AsNoTracking()
                .Where(p => p.CreatedAt >= period.Start && p.CreatedAt < period.End)
                .GroupBy(p => p.Status)
                .Select(g => new { Status = g.Key, Count = g.Count(), Total = g.Sum(p => p.Amount) })
                .ToListAsync(cancellationToken);

            var returns = await _context.ReturnRequests
                .AsNoTracking()
                .Where(r => r.CreatedAt >= period.Start && r.CreatedAt < period.End)
                .GroupBy(r => r.Status)
                .Select(g => new { Status = g.Key, Count = g.Count(), Total = g.Sum(r => r.RefundAmount ?? 0m) })
                .ToListAsync(cancellationToken);

            var returned = await _context.ReturnItems
                .AsNoTracking()
                .Where(i => i.ReturnRequest.CreatedAt >= period.Start
                    && i.ReturnRequest.CreatedAt < period.End
                    && i.ReturnRequest.Status != ReturnStatus.Rejected
                    && i.ReturnRequest.Status != ReturnStatus.Cancelled)
                .Select(i => new { i.OrderItem.ProductId, i.OrderItem.ProductName, i.Quantity })
                .ToListAsync(cancellationToken);

            var finished = payments.Where(p => p.Status != PaymentStatus.Pending).Sum(p => p.Count);

            var failed = payments.Where(p => p.Status == PaymentStatus.Failed).Sum(p => p.Count);

            return new OperationsReportDto
            {
                OrderStatuses = orders
                    .OrderBy(o => o.Status)
                    .Select(o => new ChartItemDto { Key = o.Status.ToString(), Label = OrderStatusNames[o.Status], Count = o.Count, Value = o.Total })
                    .ToList(),
                PaymentStatuses = payments
                    .OrderBy(p => p.Status)
                    .Select(p => new ChartItemDto { Key = p.Status.ToString(), Label = PaymentStatusNames[p.Status], Count = p.Count, Value = p.Total })
                    .ToList(),
                PaymentSuccessPercent = finished == 0 ? 0 : Math.Round((finished - failed) * 100m / finished, 1),
                PendingRefunds = await _context.Payments.CountAsync(p => p.Status == PaymentStatus.RefundRequired, cancellationToken),
                ReturnStatuses = returns
                    .OrderBy(r => r.Status)
                    .Select(r => new ChartItemDto { Key = r.Status.ToString(), Label = ReturnStatusNames[r.Status], Count = r.Count, Value = r.Total })
                    .ToList(),
                MostReturnedProducts = returned
                    .GroupBy(r => r.ProductId)
                    .Select(g => new ChartItemDto
                    {
                        Key = g.Key.ToString(),
                        Label = g.First().ProductName,
                        Count = g.Sum(r => r.Quantity),
                        Value = g.Sum(r => r.Quantity)
                    })
                    .OrderByDescending(x => x.Count)
                    .Take(TopCount)
                    .ToList()
            };
        }
    }
}
