using Microsoft.EntityFrameworkCore;
using Shop_API.DTOs.SiteDTOs;
using Shop_API.Data;
using Shop_API.Exceptions;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.ProductHelpers;
using Shop_API.Logics.IServices.ISiteServices;
using Shop_API.Models.SettingModels;
using Shop_API.Models.SiteModels;
using System.Globalization;
using System.Net.Mail;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Shop_API.Logics.Services.SiteServices
{
    public class StoreProfileService : IStoreProfileService
    {
        private const string ConcurrencyMessage = "مشخصات فروشگاه هم‌زمان تغییر کرده است. اطلاعات را دوباره دریافت کنید.";

        private sealed record SocialPlatform(string Key, string DisplayName, string[] Hosts);

        private static readonly IReadOnlyList<SocialPlatform> Platforms =
        [
            new("instagram", "اینستاگرام", ["instagram.com"]),
            new("telegram", "تلگرام", ["t.me", "telegram.me", "telegram.org"]),
            new("whatsapp", "واتس‌اپ", ["wa.me", "whatsapp.com"]),
            new("eitaa", "ایتا", ["eitaa.com"]),
            new("bale", "بله", ["ble.ir", "bale.ai"]),
            new("rubika", "روبیکا", ["rubika.ir"]),
            new("aparat", "آپارات", ["aparat.com"]),
            new("linkedin", "لینکدین", ["linkedin.com"]),
            new("x", "ایکس (توییتر)", ["x.com", "twitter.com"]),
            new("youtube", "یوتیوب", ["youtube.com", "youtu.be"])
        ];

        private static readonly Regex DomainPattern = new(
            @"^(?=.{1,253}\z)([a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?\.)+[a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?\z",
            RegexOptions.CultureInvariant);

        private static readonly Regex PhonePattern = new(@"^\+?[0-9][0-9\-() ]{3,28}[0-9]\z", RegexOptions.CultureInvariant);

        private readonly AppDbContext _context;

        public StoreProfileService(AppDbContext context)
        {
            _context = context;
        }

        private static string ToAsciiDigits(string value)
        {
            var builder = new StringBuilder(value.Length);

            foreach (var c in value)
            {
                builder.Append(c switch
                {
                    >= '۰' and <= '۹' => (char)('0' + (c - '۰')),
                    >= '٠' and <= '٩' => (char)('0' + (c - '٠')),
                    _ => c
                });
            }

            return builder.ToString();
        }

        private static string? Clean(string? value, int max, string label)
        {
            var text = value?.Trim();

            if (string.IsNullOrEmpty(text))
            {
                return null;
            }

            if (text.Length > max)
            {
                throw new ArgumentException($"{label} نباید بیشتر از {max} کاراکتر باشد.");
            }

            return text;
        }

        private static string? NormalizeDomain(string? input)
        {
            var value = input?.Trim();

            if (string.IsNullOrEmpty(value))
            {
                return null;
            }

            if (value.Contains("://", StringComparison.Ordinal))
            {
                if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
                {
                    throw new ArgumentException("دامنه معتبر نیست.");
                }

                value = uri.IdnHost;
            }
            else
            {
                value = value.Split('/', '?', '#')[0];
            }

            value = value.TrimEnd('.');

            try
            {
                value = new IdnMapping().GetAscii(value).ToLowerInvariant();
            }
            catch (ArgumentException)
            {
                throw new ArgumentException("دامنه معتبر نیست.");
            }

            if (!DomainPattern.IsMatch(value))
            {
                throw new ArgumentException("دامنه باید به شکل example.ir باشد؛ بدون پورت، مسیر یا فاصله.");
            }

            return value;
        }

        private static string? NormalizePhone(string? input)
        {
            var value = input?.Trim();

            if (string.IsNullOrEmpty(value))
            {
                return null;
            }

            value = ToAsciiDigits(value);

            if (!PhonePattern.IsMatch(value))
            {
                throw new ArgumentException("شماره‌ی تلفن معتبر نیست.");
            }

            return value;
        }

        private static string? NormalizeEmail(string? input)
        {
            var value = input?.Trim();

            if (string.IsNullOrEmpty(value))
            {
                return null;
            }

            if (value.Length > 254 || !MailAddress.TryCreate(value, out var address) || address.Address != value || !address.Host.Contains('.'))
            {
                throw new ArgumentException("ایمیل معتبر نیست.");
            }

            return value.ToLowerInvariant();
        }

        private static bool HostMatches(string host, string[] allowed)
        {
            return allowed.Any(h => host == h || host.EndsWith("." + h, StringComparison.Ordinal));
        }

        private static List<SocialLinkDto> NormalizeLinks(List<SocialLinkDto>? links)
        {
            var result = new List<SocialLinkDto>();

            if (links == null || links.Count == 0)
            {
                return result;
            }

            if (links.Count > Platforms.Count)
            {
                throw new ArgumentException("تعداد شبکه‌های اجتماعی بیش از حد مجاز است.");
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);

            foreach (var link in links)
            {
                var key = link.Platform?.Trim().ToLowerInvariant() ?? string.Empty;

                var platform = Platforms.FirstOrDefault(p => p.Key == key)
                    ?? throw new ArgumentException($"شبکه‌ی اجتماعی «{link.Platform}» پشتیبانی نمی‌شود.");

                if (!seen.Add(key))
                {
                    throw new ArgumentException($"شبکه‌ی «{platform.DisplayName}» فقط یک بار می‌تواند ثبت شود.");
                }

                var url = link.Url?.Trim() ?? string.Empty;

                if (url.Length > 300 || !Uri.TryCreate(url, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
                {
                    throw new ArgumentException($"نشانی «{platform.DisplayName}» باید یک آدرس کامل http یا https باشد.");
                }

                if (!HostMatches(uri.IdnHost.ToLowerInvariant(), platform.Hosts))
                {
                    throw new ArgumentException($"نشانی «{platform.DisplayName}» باید متعلق به این شبکه باشد ({string.Join("، ", platform.Hosts)}).");
                }

                result.Add(new SocialLinkDto { Platform = key, Url = uri.AbsoluteUri });
            }

            return result;
        }

        private static List<SocialLinkDto> ReadLinks(string stored)
        {
            try
            {
                return JsonSerializer.Deserialize<List<SocialLinkDto>>(stored) ?? [];
            }
            catch (JsonException)
            {
                return [];
            }
        }

        private static string? BaseUrl(string? domain) => domain == null ? null : $"https://{domain}";

        private async Task<StoreProfile> ReadAsync(CancellationToken cancellationToken)
        {
            return await _context.StoreProfiles
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == StoreProfile.SingletonId, cancellationToken)
                ?? new StoreProfile();
        }

        private static StoreProfileDto ToDto(StoreProfile profile)
        {
            return new StoreProfileDto
            {
                Name = profile.Name,
                ShortName = profile.ShortName,
                Tagline = profile.Tagline,
                ShortDescription = profile.ShortDescription,
                Domain = profile.Domain,
                BaseUrl = BaseUrl(profile.Domain),
                Phone = profile.Phone,
                Email = profile.Email,
                Address = profile.Address,
                ResponseHours = profile.ResponseHours,
                SocialLinks = ReadLinks(profile.SocialLinks),
                AvailablePlatforms = Platforms.Select(p => new SocialPlatformDto { Key = p.Key, DisplayName = p.DisplayName }).ToList(),
                UpdatedAt = profile.RowVersion == null ? null : profile.UpdatedAt,
                RowVersion = profile.RowVersion == null ? RowVersionGuard.UnsetStamp : Convert.ToBase64String(profile.RowVersion)
            };
        }

        public async Task<StoreProfileDto> GetAsync(CancellationToken cancellationToken = default)
            => ToDto(await ReadAsync(cancellationToken));

        public async Task<PublicStoreProfileDto> GetPublicAsync(CancellationToken cancellationToken = default)
        {
            var profile = await ReadAsync(cancellationToken);

            return new PublicStoreProfileDto
            {
                Name = profile.Name,
                ShortName = profile.ShortName,
                Tagline = profile.Tagline,
                ShortDescription = profile.ShortDescription,
                Domain = profile.Domain,
                BaseUrl = BaseUrl(profile.Domain),
                Phone = profile.Phone,
                Email = profile.Email,
                Address = profile.Address,
                ResponseHours = profile.ResponseHours,
                SocialLinks = ReadLinks(profile.SocialLinks)
            };
        }

        public async Task<StoreProfileDto> EditAsync(EditStoreProfileDto dto, int adminId, CancellationToken cancellationToken = default)
        {
            var name = Clean(dto.Name, 120, "نام فروشگاه") ?? throw new ArgumentException("نام فروشگاه الزامی است.");
            var shortName = Clean(dto.ShortName, 40, "نام کوتاه");
            var tagline = Clean(dto.Tagline, 150, "شعار");
            var description = Clean(dto.ShortDescription, 300, "توضیح کوتاه");
            var domain = NormalizeDomain(dto.Domain);
            var phone = NormalizePhone(dto.Phone);
            var email = NormalizeEmail(dto.Email);
            var address = Clean(dto.Address, 500, "نشانی");
            var hours = Clean(dto.ResponseHours, 200, "ساعات پاسخ‌گویی");
            var links = NormalizeLinks(dto.SocialLinks);

            var profile = await _context.StoreProfiles.FirstOrDefaultAsync(s => s.Id == StoreProfile.SingletonId, cancellationToken);

            RowVersionGuard.EnsureCurrent(profile == null ? null : Convert.ToBase64String(profile.RowVersion), dto.RowVersion);

            if (profile == null)
            {
                profile = new StoreProfile();

                _context.StoreProfiles.Add(profile);
            }

            profile.Name = name;
            profile.ShortName = shortName;
            profile.Tagline = tagline;
            profile.ShortDescription = description;
            profile.Domain = domain;
            profile.Phone = phone;
            profile.Email = email;
            profile.Address = address;
            profile.ResponseHours = hours;
            profile.SocialLinks = JsonSerializer.Serialize(links);
            profile.UpdatedByUserId = adminId;
            profile.UpdatedAt = DateTime.UtcNow;

            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                throw new ConflictException(ConcurrencyMessage);
            }

            return ToDto(profile);
        }
    }
}
