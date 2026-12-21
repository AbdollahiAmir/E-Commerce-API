using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Shop_API.DTOs.AnalyticsDTOs;
using Shop_API.Data;
using Shop_API.Exceptions;
using Shop_API.Logics.IServices.IAnalyticsServices;
using Shop_API.Models.AnalyticsModels;
using Shop_API.Models.AttributeModels;
using Shop_API.Models.BlogModels;
using Shop_API.Models.BrandModels;
using Shop_API.Models.CategoryModels;
using Shop_API.Models.ProductModels;

namespace Shop_API.Logics.Services.AnalyticsServices
{
    public class PageViewService : IPageViewService
    {
        private const int OffsetMinutes = 210;
        private const int DefaultDays = 30;
        private const int MaxDays = 366;
        private const int MaxLimit = 50;

        private static readonly TimeSpan ViewWindow = TimeSpan.FromMinutes(30);

        private static readonly string[] BotMarkers = ["bot", "crawl", "spider", "slurp", "headless", "preview", "monitor", "curl", "wget"];

        private readonly AppDbContext _context;
        private readonly IMemoryCache _cache;

        public PageViewService(AppDbContext context, IMemoryCache cache)
        {
            _context = context;
            _cache = cache;
        }

        private static DateOnly Today() => DateOnly.FromDateTime(DateTime.UtcNow.AddMinutes(OffsetMinutes));

        private static bool IsBot(string? userAgent)
        {
            if (string.IsNullOrWhiteSpace(userAgent))
            {
                return true;
            }

            return BotMarkers.Any(marker => userAgent.Contains(marker, StringComparison.OrdinalIgnoreCase));
        }

        private async Task<int?> ResolveAsync(PageType type, string slug, CancellationToken cancellationToken)
        {
            var value = slug.Trim();

            switch (type)
            {
                case PageType.Product:
                    return await _context.Products.AsNoTracking()
                        .Where(p => p.Slug == value && p.IsActive && p.Variants.Any(v => v.IsActive) && (p.Type != ProductType.Downloadable || p.Files.Any()))
                        .Select(p => (int?)p.Id)
                        .FirstOrDefaultAsync(cancellationToken);

                case PageType.Category:
                    return await _context.Categories.AsNoTracking()
                        .Where(c => c.Slug == value && c.IsActive)
                        .Select(c => (int?)c.Id)
                        .FirstOrDefaultAsync(cancellationToken);

                case PageType.Brand:
                    return await _context.Brands.AsNoTracking()
                        .Where(b => b.Slug == value && b.IsActive)
                        .Select(b => (int?)b.Id)
                        .FirstOrDefaultAsync(cancellationToken);

                default:
                    return null;
            }
        }

        public async Task TrackAsync(PageType type, string slug, string viewerKey, string? userAgent, CancellationToken cancellationToken = default)
        {
            var id = await ResolveAsync(type, slug, cancellationToken)
                ?? throw new NotFoundException("صفحه‌ی مورد نظر یافت نشد.");

            if (IsBot(userAgent))
            {
                return;
            }

            var key = $"page-view:{(int)type}:{id}:{viewerKey}";

            if (_cache.TryGetValue(key, out _))
            {
                return;
            }

            _cache.Set(key, true, ViewWindow);

            await CountAsync(type, id, cancellationToken);
        }

        public async Task CountAsync(PageType type, int targetId, CancellationToken cancellationToken = default)
        {
            var date = Today().ToDateTime(TimeOnly.MinValue);

            var typeValue = (int)type;

            await _context.Database.ExecuteSqlInterpolatedAsync($@"
MERGE [PageViewStats] WITH (HOLDLOCK) AS t
USING (SELECT CAST({date} AS date) AS [Date], {typeValue} AS [Type], {targetId} AS [TargetId]) AS s
ON t.[Date] = s.[Date] AND t.[Type] = s.[Type] AND t.[TargetId] = s.[TargetId]
WHEN MATCHED THEN UPDATE SET [Views] = t.[Views] + 1
WHEN NOT MATCHED THEN INSERT ([Date], [Type], [TargetId], [Views]) VALUES (s.[Date], s.[Type], s.[TargetId], 1);", cancellationToken);
        }

        private static (DateOnly From, DateOnly To) ResolveRange(DateOnly? from, DateOnly? to)
        {
            var end = to ?? Today();

            var start = from ?? end.AddDays(-(DefaultDays - 1));

            if (start > end)
            {
                throw new ArgumentException("تاریخ شروع نباید بعد از تاریخ پایان باشد.");
            }

            if (end.DayNumber - start.DayNumber + 1 > MaxDays)
            {
                throw new ArgumentException($"بازه‌ی گزارش نباید بیشتر از {MaxDays} روز باشد.");
            }

            return (start, end);
        }

        private IQueryable<PageViewStat> Scoped(PageType? type, DateOnly from, DateOnly to, int? onlyAuthorId)
        {
            var query = _context.PageViewStats.AsNoTracking().Where(s => s.Date >= from && s.Date <= to);

            if (type.HasValue)
            {
                query = query.Where(s => s.Type == type.Value);
            }

            if (onlyAuthorId.HasValue)
            {
                var author = onlyAuthorId.Value;

                query = query.Where(s => s.Type == PageType.Blog
                    && _context.BlogPosts.Any(p => p.Id == s.TargetId && p.AuthorUserId == author));
            }

            return query;
        }

        public async Task<PageViewTrendDto> GetTrendAsync(PageType? type, DateOnly? from, DateOnly? to, int? onlyAuthorId, CancellationToken cancellationToken = default)
        {
            var (start, end) = ResolveRange(from, to);

            var rows = await Scoped(type, start, end, onlyAuthorId)
                .GroupBy(s => s.Date)
                .Select(g => new { Date = g.Key, Views = g.Sum(s => s.Views) })
                .ToListAsync(cancellationToken);

            var byDate = rows.ToDictionary(r => r.Date, r => r.Views);

            var points = new List<PageViewPointDto>();

            for (var day = start; day <= end; day = day.AddDays(1))
            {
                points.Add(new PageViewPointDto { Date = day, Views = byDate.GetValueOrDefault(day) });
            }

            return new PageViewTrendDto
            {
                From = start,
                To = end,
                Total = points.Sum(p => p.Views),
                Points = points
            };
        }

        public async Task<IReadOnlyList<PageViewItemDto>> GetTopAsync(PageType type, DateOnly? from, DateOnly? to, int limit, int? onlyAuthorId, CancellationToken cancellationToken = default)
        {
            if (limit < 1 || limit > MaxLimit)
            {
                throw new ArgumentException($"تعداد نتایج باید بین ۱ تا {MaxLimit} باشد.");
            }

            var (start, end) = ResolveRange(from, to);

            var top = await Scoped(type, start, end, onlyAuthorId)
                .GroupBy(s => s.TargetId)
                .Select(g => new { Id = g.Key, Views = g.Sum(s => s.Views) })
                .OrderByDescending(x => x.Views)
                .ThenBy(x => x.Id)
                .Take(limit)
                .ToListAsync(cancellationToken);

            var ids = top.Select(t => t.Id).ToList();

            var names = type switch
            {
                PageType.Product => await _context.Products.AsNoTracking().Where(p => ids.Contains(p.Id)).Select(p => new { p.Id, Name = p.Name, p.Slug }).ToListAsync(cancellationToken),
                PageType.Category => await _context.Categories.AsNoTracking().Where(c => ids.Contains(c.Id)).Select(c => new { c.Id, Name = c.Name, c.Slug }).ToListAsync(cancellationToken),
                PageType.Brand => await _context.Brands.AsNoTracking().Where(b => ids.Contains(b.Id)).Select(b => new { b.Id, Name = b.Name, b.Slug }).ToListAsync(cancellationToken),
                _ => await _context.BlogPosts.AsNoTracking().Where(p => ids.Contains(p.Id)).Select(p => new { p.Id, Name = p.Title, p.Slug }).ToListAsync(cancellationToken)
            };

            var lookup = names.ToDictionary(n => n.Id);

            return top
                .Where(t => lookup.ContainsKey(t.Id))
                .Select(t => new PageViewItemDto
                {
                    Id = t.Id,
                    Name = lookup[t.Id].Name,
                    Slug = lookup[t.Id].Slug,
                    Views = t.Views
                })
                .ToList();
        }
    }
}
