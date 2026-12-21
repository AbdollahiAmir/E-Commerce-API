using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Shop_API.Constants;
using Shop_API.DTOs.PageDTOs;
using Shop_API.Data;
using Shop_API.Exceptions;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.MediaHelpers;
using Shop_API.Logics.Helpers.ProductHelpers;
using Shop_API.Logics.IServices.IMediaServices;
using Shop_API.Logics.IServices.IPageServices;
using Shop_API.Models.PageModels;
using System.Text.RegularExpressions;

namespace Shop_API.Logics.Services.PageServices
{
    public class StaticPageService : IStaticPageService
    {
        private static readonly Regex KeyPattern = new(@"^[a-z0-9][a-z0-9._-]{0,79}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private readonly AppDbContext _context;
        private readonly IMediaService _mediaService;

        public StaticPageService(AppDbContext context, IMediaService mediaService)
        {
            _context = context;
            _mediaService = mediaService;
        }

        public IReadOnlyList<string> GetKeys() => StaticPages.Keys;

        private static string RequirePage(string pageKey)
        {
            var key = (pageKey ?? string.Empty).Trim().ToLowerInvariant();

            if (!StaticPages.Keys.Contains(key))
            {
                throw new NotFoundException("صفحه‌ی مورد نظر یافت نشد.");
            }

            return key;
        }

        private static StaticSlotDto ToDto(StaticPageSlot s) => new()
        {
            Key = s.SlotKey,
            Type = s.Type.ToString().ToLowerInvariant(),
            Text = s.Text,
            Url = s.Url,
            MediaId = s.MediaId,
            ImageUrl = s.MediaId.HasValue ? "/api/media/" + s.MediaId.Value + "/file" : null,
            Alt = s.Alt
        };

        private async Task<StaticPageContentDto> LoadAsync(string key, CancellationToken cancellationToken)
        {
            var rows = await _context.StaticPageSlots.AsNoTracking().Where(s => s.PageKey == key).OrderBy(s => s.SlotKey).ToListAsync(cancellationToken);

            return new StaticPageContentDto
            {
                PageKey = key,
                Slots = rows.Select(ToDto).ToList(),
                UpdatedAt = rows.Count == 0 ? null : rows.Max(r => r.UpdatedAt)
            };
        }

        public Task<StaticPageContentDto> GetAsync(string pageKey, CancellationToken cancellationToken = default)
            => LoadAsync(RequirePage(pageKey), cancellationToken);

        private static string? CleanText(string? value)
        {
            var text = value?.Replace("\r\n", "\n").Trim();

            if (string.IsNullOrEmpty(text))
            {
                return null;
            }

            if (text.Length > StaticPages.MaxTextLength || text.Any(c => char.IsControl(c) && c != '\n'))
            {
                throw new ArgumentException($"متن باید حداکثر {StaticPages.MaxTextLength} نویسه و بدون نویسه‌ی کنترلی باشد.");
            }

            return text;
        }

        private static string? CleanUrl(string? value)
        {
            var text = value?.Trim();

            if (string.IsNullOrEmpty(text))
            {
                return null;
            }

            if (text.Length > 500 || text.Any(c => char.IsControl(c) || char.IsWhiteSpace(c) || c == '\\'))
            {
                throw new ArgumentException("نشانی لینک معتبر نیست.");
            }

            var relative = text.StartsWith('/') && !text.StartsWith("//");

            var secure = Uri.TryCreate(text, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps && !string.IsNullOrEmpty(uri.Host);

            if (!relative && !secure)
            {
                throw new ArgumentException("نشانی لینک باید با https:// یا / شروع شود.");
            }

            return text;
        }

        public async Task<StaticPageContentDto> SaveAsync(int actorId, string pageKey, SaveStaticPageContentDto dto, CancellationToken cancellationToken = default)
        {
            var key = RequirePage(pageKey);

            var items = dto.Slots ?? [];

            var keys = new HashSet<string>();

            foreach (var item in items)
            {
                var slotKey = (item.Key ?? string.Empty).Trim().ToLowerInvariant();

                if (!KeyPattern.IsMatch(slotKey))
                {
                    throw new ArgumentException("کلید بخش فقط می‌تواند شامل حروف کوچک انگلیسی، عدد، نقطه، خط تیره و زیرخط باشد.");
                }

                if (!keys.Add(slotKey))
                {
                    throw new ArgumentException($"کلید «{slotKey}» تکراری است.");
                }

                item.Key = slotKey;
            }

            List<Guid> freed = [];

            await using (var transaction = await _context.Database.BeginTransactionAsync(cancellationToken))
            {
                var existing = await _context.StaticPageSlots.Where(s => s.PageKey == key).ToListAsync(cancellationToken);

                if (existing.Count + items.Count(i => existing.All(e => e.SlotKey != i.Key)) > StaticPages.MaxSlotsPerPage)
                {
                    throw new ArgumentException($"هر صفحه حداکثر {StaticPages.MaxSlotsPerPage} بخش قابل ویرایش دارد.");
                }

                var newMedia = items.Where(i => i.MediaId.HasValue).Select(i => i.MediaId!.Value).Distinct().OrderBy(m => m).ToList();

                foreach (var mediaId in newMedia)
                {
                    await MediaLockHelper.EnsureAvailableAsync(_context, mediaId, cancellationToken);
                }

                if (newMedia.Count > 0)
                {
                    var images = await _context.Media.CountAsync(m => newMedia.Contains(m.Id) && !m.IsDeleting && !m.IsUploading && m.ContentType.StartsWith("image/"), cancellationToken);

                    if (images != newMedia.Count)
                    {
                        throw new ArgumentException("تصویر انتخاب‌شده معتبر نیست.");
                    }
                }

                var now = DateTime.UtcNow;

                foreach (var item in items)
                {
                    var slot = existing.FirstOrDefault(e => e.SlotKey == item.Key);

                    var text = CleanText(item.Text);
                    var url = CleanUrl(item.Url);
                    var alt = CleanText(item.Alt);

                    if (alt is { Length: > 200 })
                    {
                        throw new ArgumentException("متن جایگزین تصویر حداکثر ۲۰۰ نویسه است.");
                    }

                    var empty = text == null && url == null && !item.MediaId.HasValue;

                    if (empty)
                    {
                        if (slot != null)
                        {
                            if (slot.MediaId.HasValue)
                            {
                                freed.Add(slot.MediaId.Value);
                            }

                            _context.StaticPageSlots.Remove(slot);
                        }

                        continue;
                    }

                    if (!Enum.TryParse<StaticSlotType>(item.Type, true, out var type) || !Enum.IsDefined(type))
                    {
                        throw new ArgumentException($"نوع بخش «{item.Key}» باید text، link یا image باشد.");
                    }

                    switch (type)
                    {
                        case StaticSlotType.Text:
                            if (text == null || url != null || item.MediaId.HasValue)
                            {
                                throw new ArgumentException($"بخش «{item.Key}» از نوع متن است و فقط text می‌پذیرد.");
                            }

                            alt = null;
                            break;
                        case StaticSlotType.Link:
                            if (url == null || item.MediaId.HasValue)
                            {
                                throw new ArgumentException($"بخش «{item.Key}» از نوع لینک است و url الزامی است.");
                            }

                            break;
                        case StaticSlotType.Image:
                            if (!item.MediaId.HasValue || text != null || url != null)
                            {
                                throw new ArgumentException($"بخش «{item.Key}» از نوع تصویر است و فقط mediaId و alt می‌پذیرد.");
                            }

                            if (alt == null)
                            {
                                throw new ArgumentException($"متن جایگزین (alt) تصویر «{item.Key}» الزامی است.");
                            }

                            break;
                    }

                    if (slot == null)
                    {
                        slot = new StaticPageSlot { PageKey = key, SlotKey = item.Key };

                        _context.StaticPageSlots.Add(slot);
                    }
                    else if (slot.MediaId.HasValue && slot.MediaId != item.MediaId)
                    {
                        freed.Add(slot.MediaId.Value);
                    }

                    slot.Type = type;
                    slot.Text = text;
                    slot.Url = url;
                    slot.MediaId = item.MediaId;
                    slot.Alt = alt;
                    slot.UpdatedAt = now;
                    slot.UpdatedByUserId = actorId;
                }

                try
                {
                    await _context.SaveChangesAsync(cancellationToken);
                }
                catch (DbUpdateException exception) when (exception.GetBaseException() is SqlException { Number: 2601 or 2627 })
                {
                    throw new ConflictException("این بخش همزمان توسط کاربر دیگری ذخیره شد. دوباره تلاش کنید.");
                }

                await transaction.CommitAsync(cancellationToken);
            }

            if (freed.Count > 0)
            {
                await _mediaService.DeleteIfUnusedAsync(freed.Distinct().ToList());
            }

            return await LoadAsync(key, cancellationToken);
        }

        public async Task<PublicStaticPageResultDto> GetPublicAsync(string pageKey, string? ifNoneMatch, CancellationToken cancellationToken = default)
        {
            var key = RequirePage(pageKey);

            var stamp = await _context.StaticPageSlots.AsNoTracking()
                .Where(s => s.PageKey == key)
                .GroupBy(s => 1)
                .Select(g => new { Count = g.Count(), Max = g.Max(s => s.UpdatedAt) })
                .FirstOrDefaultAsync(cancellationToken);

            var etag = $"W/\"static-{key}-{stamp?.Count ?? 0}-{stamp?.Max.Ticks ?? 0}\"";

            if (!string.IsNullOrEmpty(ifNoneMatch) && ifNoneMatch.Split(',').Select(x => x.Trim()).Contains(etag))
            {
                return new PublicStaticPageResultDto { ETag = etag, NotModified = true };
            }

            return new PublicStaticPageResultDto { ETag = etag, Content = await LoadAsync(key, cancellationToken) };
        }
    }
}
