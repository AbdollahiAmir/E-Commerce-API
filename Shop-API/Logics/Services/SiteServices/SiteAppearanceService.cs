using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Shop_API.Constants;
using Shop_API.DTOs.SiteDTOs;
using Shop_API.Data;
using Shop_API.Exceptions;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.MediaHelpers;
using Shop_API.Logics.Helpers.ProductHelpers;
using Shop_API.Logics.Helpers.SiteHelpers;
using Shop_API.Logics.IServices.IMediaServices;
using Shop_API.Logics.IServices.ISiteServices;
using Shop_API.Models.SettingModels;
using Shop_API.Models.SiteModels;
using SkiaSharp;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Shop_API.Logics.Services.SiteServices
{
    public class SiteAppearanceService : ISiteAppearanceService
    {
        private const int MinFaviconSide = 192;
        private const string ConcurrencyMessage = "تنظیمات سایت هم‌زمان تغییر کرده است. اطلاعات را دوباره دریافت کنید.";
        private const string MediaDeletedMessage = "تصویر انتخاب‌شده هم‌زمان حذف شد. لطفاً دوباره تلاش کنید.";

        private static readonly int[] FaviconSizes = [32, 180, 192, 512];

        // \z به‌جای $ تا خط جدید انتهای ورودی پذیرفته نشود؛ مقدار مستقیماً داخل CSS قرار می‌گیرد
        private static readonly Regex HexColor = new(@"^#(?:[0-9a-f]{6}|[0-9a-f]{8})\z", RegexOptions.CultureInvariant);

        private readonly AppDbContext _context;
        private readonly IMediaService _mediaService;

        public SiteAppearanceService(AppDbContext context, IMediaService mediaService)
        {
            _context = context;
            _mediaService = mediaService;
        }

        private async Task<SiteAppearance> ReadAsync(CancellationToken cancellationToken)
        {
            return await _context.SiteAppearances
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == SiteAppearance.SingletonId, cancellationToken)
                ?? new SiteAppearance();
        }

        private async Task<SiteAppearance> LoadForEditAsync(string rowVersion, CancellationToken cancellationToken)
        {
            var site = await _context.SiteAppearances
                .FirstOrDefaultAsync(s => s.Id == SiteAppearance.SingletonId, cancellationToken);

            RowVersionGuard.EnsureCurrent(site == null ? null : Convert.ToBase64String(site.RowVersion), rowVersion);

            if (site == null)
            {
                site = new SiteAppearance();

                _context.SiteAppearances.Add(site);
            }

            return site;
        }

        private async Task SaveAsync(SiteAppearance site, int adminId, CancellationToken cancellationToken)
        {
            site.UpdatedByUserId = adminId;
            site.UpdatedAt = DateTime.UtcNow;

            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new ConflictException(ConcurrencyMessage);
            }
            catch (DbUpdateException exception) when (exception.GetBaseException() is SqlException { Number: 2601 or 2627 })
            {
                throw new ConflictException(ConcurrencyMessage);
            }
            catch (DbUpdateException exception) when (exception.GetBaseException() is SqlException { Number: 547 })
            {
                throw new ConflictException(MediaDeletedMessage);
            }
        }

        // کلیدهای حذف‌شده از کد و مقادیر نامعتبر دیتابیس نادیده گرفته می‌شوند
        private static Dictionary<string, string> Resolve(string stored, bool dark)
        {
            var overrides = JsonSerializer.Deserialize<Dictionary<string, string>>(stored) ?? new Dictionary<string, string>();

            return ThemeColors.All.ToDictionary(
                c => c.Key,
                c => overrides.TryGetValue(c.Key, out var value) && HexColor.IsMatch(value)
                    ? value
                    : dark ? c.DefaultDark : c.DefaultLight);
        }

        private static EnamadDto? ToEnamad(SiteAppearance site)
        {
            if (site.EnamadId == null || site.EnamadAuthCode == null)
            {
                return null;
            }

            return new EnamadDto
            {
                LinkUrl = EnamadCodeParser.LinkUrl(site.EnamadId, site.EnamadAuthCode),
                ImageUrl = EnamadCodeParser.ImageUrl(site.EnamadId, site.EnamadAuthCode),
                Html = EnamadCodeParser.BuildHtml(site.EnamadId, site.EnamadAuthCode)
            };
        }

        private static SiteAppearanceDto ToDto(SiteAppearance site)
        {
            var light = Resolve(site.LightColors, dark: false);
            var dark = Resolve(site.DarkColors, dark: true);

            return new SiteAppearanceDto
            {
                LogoMediaId = site.LogoMediaId,
                LogoAlt = site.LogoAlt,
                FaviconMediaId = site.FaviconMediaId,
                Colors = ThemeColors.All
                    .Select(c => new ThemeColorDto
                    {
                        Key = c.Key,
                        DisplayName = c.DisplayName,
                        Group = c.Group,
                        Light = light[c.Key],
                        Dark = dark[c.Key],
                        DefaultLight = c.DefaultLight,
                        DefaultDark = c.DefaultDark
                    })
                    .ToList(),
                Enamad = ToEnamad(site),
                EnamadEnabled = site.EnamadEnabled,
                EnamadVerificationCode = site.EnamadVerificationCode,
                UpdatedAt = site.RowVersion == null ? null : site.UpdatedAt,
                RowVersion = site.RowVersion == null ? RowVersionGuard.UnsetStamp : Convert.ToBase64String(site.RowVersion)
            };
        }

        public async Task<SiteAppearanceDto> GetAsync(CancellationToken cancellationToken = default)
            => ToDto(await ReadAsync(cancellationToken));

        public async Task<PublicSiteDto> GetPublicAsync(CancellationToken cancellationToken = default)
        {
            var site = await ReadAsync(cancellationToken);

            return new PublicSiteDto
            {
                LogoMediaId = site.LogoMediaId,
                LogoAlt = site.LogoAlt,
                FaviconMediaId = site.FaviconMediaId,
                LightColors = Resolve(site.LightColors, dark: false),
                DarkColors = Resolve(site.DarkColors, dark: true),
                Enamad = site.EnamadEnabled ? ToEnamad(site) : null,
                EnamadVerificationCode = site.EnamadVerificationCode
            };
        }

        public async Task<string> GetVersionAsync(CancellationToken cancellationToken = default)
        {
            var appearance = await _context.SiteAppearances.AsNoTracking().Select(s => (DateTime?)s.UpdatedAt).FirstOrDefaultAsync(cancellationToken);

            var profile = await _context.StoreProfiles.AsNoTracking().Select(s => (DateTime?)s.UpdatedAt).FirstOrDefaultAsync(cancellationToken);

            return Math.Max(appearance?.Ticks ?? 0, profile?.Ticks ?? 0).ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        public async Task<string> GetThemeCssAsync(CancellationToken cancellationToken = default)
        {
            var site = await ReadAsync(cancellationToken);

            var light = Resolve(site.LightColors, dark: false);
            var dark = Resolve(site.DarkColors, dark: true);

            var css = new StringBuilder();

            void Block(string selector, string scheme, Dictionary<string, string> colors)
            {
                css.Append(selector).Append("{color-scheme:").Append(scheme).Append(';');

                foreach (var (key, value) in colors)
                {
                    css.Append("--color-").Append(key).Append(':').Append(value).Append(';');
                }

                css.Append("}\n");
            }

            // پیش‌فرض روشن؛ حالت سیستم کاربر؛ و در نهایت انتخاب دستی با data-theme
            Block(":root", "light", light);
            css.Append("@media (prefers-color-scheme: dark){\n");
            Block(":root:not([data-theme=\"light\"])", "dark", dark);
            css.Append("}\n");
            Block(":root[data-theme=\"dark\"]", "dark", dark);

            return css.ToString();
        }

        public async Task<byte[]> GetFaviconPngAsync(int size, CancellationToken cancellationToken = default)
        {
            if (!FaviconSizes.Contains(size))
            {
                throw new ArgumentException($"اندازه‌ی فاوآیکون باید یکی از این مقادیر باشد: {string.Join("، ", FaviconSizes)}");
            }

            var mediaId = (await ReadAsync(cancellationToken)).FaviconMediaId
                ?? throw new NotFoundException("فاوآیکون تنظیم نشده است.");

            var file = await _mediaService.OpenAsync(mediaId, false, cancellationToken)
                ?? throw new NotFoundException("فایل فاوآیکون یافت نشد.");

            await using var stream = file.Stream;
            using var buffer = new MemoryStream();

            await stream.CopyToAsync(buffer, cancellationToken);

            using var source = SKBitmap.Decode(buffer.ToArray())
                ?? throw new InvalidOperationException("خواندن فاوآیکون با خطا مواجه شد.");

            using var target = new SKBitmap(size, size, source.ColorType, source.AlphaType);

            using (var canvas = new SKCanvas(target))
            {
                canvas.Clear(SKColors.Transparent);
                canvas.DrawBitmap(source, new SKRect(0, 0, size, size), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
                canvas.Flush();
            }

            using var image = SKImage.FromBitmap(target);
            using var data = image.Encode(SKEncodedImageFormat.Png, 100);

            return data.ToArray();
        }

        public async Task<SiteAppearanceDto> EditAsync(EditSiteAppearanceDto dto, int adminId, CancellationToken cancellationToken = default)
        {
            if (dto.LogoMediaId.HasValue && dto.RemoveLogo)
                throw new ArgumentException("نمی‌توان هم‌زمان لوگوی جدید تعیین کرد و لوگوی فعلی را حذف کرد.");

            if (dto.FaviconMediaId.HasValue && dto.RemoveFavicon)
                throw new ArgumentException("نمی‌توان هم‌زمان فاوآیکون جدید تعیین کرد و فاوآیکون فعلی را حذف کرد.");

            var hasEnamadCode = !string.IsNullOrWhiteSpace(dto.EnamadCode);

            if (hasEnamadCode && dto.RemoveEnamad)
                throw new ArgumentException("نمی‌توان هم‌زمان کد اینماد جدید ثبت کرد و کد فعلی را حذف کرد.");

            await using var transaction =
                await _context.Database.BeginTransactionAsync(cancellationToken);

            var site = await LoadForEditAsync(dto.RowVersion, cancellationToken);

            var previousLogo = site.LogoMediaId;
            var previousFavicon = site.FaviconMediaId;

            if (dto.RemoveLogo)
            {
                site.LogoMediaId = null;
                site.LogoAlt = null;
            }
            else if (dto.LogoMediaId.HasValue && dto.LogoMediaId != site.LogoMediaId)
            {
                await MediaLockHelper.EnsureAvailableAsync(_context, dto.LogoMediaId.Value, cancellationToken);

                site.LogoMediaId = dto.LogoMediaId;
            }

            if (dto.LogoAlt != null && site.LogoMediaId.HasValue)
            {
                site.LogoAlt = string.IsNullOrWhiteSpace(dto.LogoAlt) ? null : dto.LogoAlt.Trim();
            }

            if (dto.RemoveFavicon)
            {
                site.FaviconMediaId = null;
            }
            else if (dto.FaviconMediaId.HasValue && dto.FaviconMediaId != site.FaviconMediaId)
            {
                await MediaLockHelper.EnsureAvailableAsync(_context, dto.FaviconMediaId.Value, cancellationToken);

                var isValid = await _context.Media.AnyAsync(
                    m => m.Id == dto.FaviconMediaId && m.Width == m.Height && m.Width >= MinFaviconSide,
                    cancellationToken);

                if (!isValid)
                    throw new ArgumentException($"فاوآیکون باید مربع و حداقل {MinFaviconSide}×{MinFaviconSide} پیکسل باشد.");

                site.FaviconMediaId = dto.FaviconMediaId;
            }

            if (dto.RemoveEnamad)
            {
                site.EnamadId = null;
                site.EnamadAuthCode = null;
                site.EnamadEnabled = false;
            }
            else if (hasEnamadCode)
            {
                (site.EnamadId, site.EnamadAuthCode) = EnamadCodeParser.Parse(dto.EnamadCode!);
            }

            if (dto.EnamadEnabled.HasValue)
            {
                if (dto.EnamadEnabled.Value && site.EnamadId == null)
                    throw new ArgumentException("برای فعال کردن اینماد ابتدا کد آن را ثبت کنید.");

                site.EnamadEnabled = dto.EnamadEnabled.Value;
            }

            if (dto.EnamadVerificationCode != null)
            {
                site.EnamadVerificationCode = dto.EnamadVerificationCode.Length == 0 ? null : dto.EnamadVerificationCode;
            }

            await SaveAsync(site, adminId, cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            var replaced = new[] { (previousLogo, site.LogoMediaId), (previousFavicon, site.FaviconMediaId) }
                .Where(p => p.Item1.HasValue && p.Item1 != p.Item2)
                .Select(p => p.Item1!.Value)
                .ToList();

            if (replaced.Count > 0)
                await _mediaService.DeleteIfUnusedAsync(replaced);

            return ToDto(site);
        }

        public async Task<SiteAppearanceDto> EditPaletteAsync(string mode, EditThemePaletteDto dto, int adminId, CancellationToken cancellationToken = default)
        {
            var dark = mode switch
            {
                ThemeColors.Light => false,
                ThemeColors.Dark => true,
                _ => throw new NotFoundException("پالت مورد نظر یافت نشد.")
            };

            var overrides = new Dictionary<string, string>();

            foreach (var (key, value) in dto.Colors)
            {
                var definition = ThemeColors.All.FirstOrDefault(c => c.Key == key)
                    ?? throw new ArgumentException($"رنگ «{key}» تعریف نشده است.");

                var color = value?.Trim().ToLowerInvariant() ?? string.Empty;

                if (!HexColor.IsMatch(color))
                    throw new ArgumentException($"کد رنگ «{definition.DisplayName}» باید به شکل #RRGGBB یا #RRGGBBAA باشد.");

                if (color != (dark ? definition.DefaultDark : definition.DefaultLight))
                    overrides[key] = color;
            }

            var site = await LoadForEditAsync(dto.RowVersion, cancellationToken);

            var json = JsonSerializer.Serialize(overrides);

            if (dark)
                site.DarkColors = json;
            else
                site.LightColors = json;

            await SaveAsync(site, adminId, cancellationToken);

            return ToDto(site);
        }

        public async Task<SiteAppearanceDto> ResetPaletteAsync(string mode, string rowVersion, int adminId, CancellationToken cancellationToken = default)
        {
            const string All = "all";

            if (mode != All && mode != ThemeColors.Light && mode != ThemeColors.Dark)
            {
                throw new NotFoundException("پالت مورد نظر یافت نشد.");
            }

            if (string.IsNullOrWhiteSpace(rowVersion))
            {
                throw new ArgumentException("نسخه‌ی رکورد (rowVersion) الزامی است.");
            }

            var site = await LoadForEditAsync(rowVersion, cancellationToken);

            if (mode != ThemeColors.Dark)
            {
                site.LightColors = "{}";
            }

            if (mode != ThemeColors.Light)
            {
                site.DarkColors = "{}";
            }

            await SaveAsync(site, adminId, cancellationToken);

            return ToDto(site);
        }
    }
}
