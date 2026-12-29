using Microsoft.EntityFrameworkCore;
using Shop_API.Data;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.DTOs.PageDTOs;
using Shop_API.Exceptions;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.IServices.IPageServices;
using Shop_API.Models.PageModels;
using System.Text.RegularExpressions;

namespace Shop_API.Logics.Services.PageServices
{
    public class PageService : IPageService
    {
        private readonly AppDbContext _context;
        private static readonly Regex SlugPattern = new("^[a-z0-9]+(?:-[a-z0-9]+)*$", RegexOptions.Compiled | RegexOptions.CultureInvariant);
        private static readonly HashSet<string> ReservedSlugs = ["home", "products", "blog", "brands", "categories", "account", "cart", "checkout", "login", "register", "access-denied", "admin", "payment"];

        public PageService(AppDbContext context) => _context = context;

        private static string ValidateSlug(string slug)
        {
            var value = slug.Trim().ToLowerInvariant();
            if (value.Length is < 2 or > 100 || !SlugPattern.IsMatch(value))
                throw new ArgumentException("نشانی صفحه معتبر نیست. فقط حروف انگلیسی کوچک، عدد و خط تیره مجاز است.");
            return value;
        }

        private async Task ValidateOgImageAsync(Guid? mediaId, CancellationToken cancellationToken)
        {
            if (!mediaId.HasValue) return;
            var valid = await _context.Media.AnyAsync(m => m.Id == mediaId.Value && !m.IsDeleting && !m.IsUploading && m.ContentType.StartsWith("image/"), cancellationToken);
            if (!valid) throw new ArgumentException("تصویر سئو معتبر نیست یا در دسترس قرار ندارد.");
        }

        private async Task ValidateContentMediaAsync(string content, CancellationToken cancellationToken)
        {
            var ids = HtmlContentSanitizer.ExtractMediaIds(content);
            if (ids.Count == 0) return;
            var count = await _context.Media.CountAsync(m => ids.Contains(m.Id) && !m.IsDeleting && !m.IsUploading && m.ContentType.StartsWith("image/"), cancellationToken);
            if (count != ids.Count) throw new ArgumentException("یک یا چند تصویر موجود در محتوای صفحه معتبر نیست.");
        }

        private static string? Clean(string? value, int max)
        {
            var result = value?.Trim();
            if (string.IsNullOrEmpty(result)) return null;
            if (result.Length > max) throw new ArgumentException("طول یکی از فیلدهای صفحه بیش از حد مجاز است.");
            return result;
        }

        private static AdminPageListDto ToList(Page page) => new()
        {
            Id = page.Id,
            Slug = page.Slug,
            Title = page.Title,
            Type = page.Type,
            SystemKey = page.SystemKey,
            IsActive = page.IsActive,
            ShowInHeader = page.ShowInHeader,
            ShowInFooter = page.ShowInFooter,
            MenuOrder = page.MenuOrder,
            CreatedAt = page.CreatedAt,
            UpdatedAt = page.UpdatedAt
        };

        private static AdminPageDto ToAdmin(Page page) => new()
        {
            Id = page.Id,
            Slug = page.Slug,
            Title = page.Title,
            Type = page.Type,
            SystemKey = page.SystemKey,
            IsActive = page.IsActive,
            ShowInHeader = page.ShowInHeader,
            ShowInFooter = page.ShowInFooter,
            MenuOrder = page.MenuOrder,
            CreatedAt = page.CreatedAt,
            UpdatedAt = page.UpdatedAt,
            Content = page.Type == "CUSTOM" ? page.Content : null,
            MetaTitle = page.MetaTitle,
            MetaDescription = page.MetaDescription,
            MetaKeywords = page.MetaKeywords,
            OgImageMediaId = page.OgImageMediaId,
            OgImageUrl = page.OgImageMediaId.HasValue ? $"/api/media/{page.OgImageMediaId.Value}/file" : null
        };

        public async Task<PagedResult<AdminPageListDto>> GetPagedAsync(int page, int pageSize, string? search, string? type, bool? isActive, CancellationToken cancellationToken = default)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 100);
            var query = _context.Pages.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(p => p.Title.Contains(term) || p.Slug.Contains(term));
            }
            if (!string.IsNullOrWhiteSpace(type))
            {
                var normalizedType = type.Trim().ToUpperInvariant();
                if (normalizedType is not ("SYSTEM" or "CUSTOM")) throw new ArgumentException("نوع صفحه معتبر نیست.");
                query = query.Where(p => p.Type == normalizedType);
            }
            if (isActive.HasValue) query = query.Where(p => p.IsActive == isActive.Value);
            var total = await query.CountAsync(cancellationToken);
            var items = await query.OrderBy(p => p.Type).ThenBy(p => p.Title)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .Select(p => new AdminPageListDto
                {
                    Id = p.Id, Slug = p.Slug, Title = p.Title, Type = p.Type,
                    SystemKey = p.SystemKey, IsActive = p.IsActive, ShowInHeader = p.ShowInHeader,
                    ShowInFooter = p.ShowInFooter, MenuOrder = p.MenuOrder, CreatedAt = p.CreatedAt, UpdatedAt = p.UpdatedAt
                }).ToListAsync(cancellationToken);
            return new PagedResult<AdminPageListDto>
            {
                Items = items, Page = page, PageSize = pageSize, TotalCount = total
            };
        }

        public async Task<AdminPageDto> CreateAsync(int actorId, SavePageDto dto, CancellationToken cancellationToken = default)
        {
            var title = Clean(dto.Title, 150) ?? throw new ArgumentException("عنوان صفحه الزامی است.");
            var slug = ValidateSlug(dto.Slug);
            if (ReservedSlugs.Contains(slug)) throw new ArgumentException("این نشانی برای مسیرهای اصلی فروشگاه رزرو شده است.");
            await ValidateOgImageAsync(dto.OgImageMediaId, cancellationToken);
            if (await _context.Pages.AnyAsync(p => p.Slug == slug, cancellationToken))
                throw new ConflictException("این نشانی قبلاً استفاده شده است.");
            var content = HtmlContentSanitizer.Clean(dto.Content);
            if (string.IsNullOrWhiteSpace(content)) throw new ArgumentException("محتوای صفحه الزامی است.");
            await ValidateContentMediaAsync(content, cancellationToken);
            var page = new Page
            {
                Title = title, Slug = slug, Type = "CUSTOM", SystemKey = null, Content = content,
                IsActive = dto.IsActive, ShowInHeader = dto.ShowInHeader, ShowInFooter = dto.ShowInFooter, MenuOrder = dto.MenuOrder,
                MetaTitle = Clean(dto.MetaTitle, 200), MetaDescription = Clean(dto.MetaDescription, 320),
                MetaKeywords = Clean(dto.MetaKeywords, 500), OgImageMediaId = dto.OgImageMediaId,
                CreatedAt = DateTime.UtcNow, CreatedByUserId = actorId, UpdatedByUserId = actorId,
            };
            _context.Pages.Add(page);
            await _context.SaveChangesAsync(cancellationToken);
            return ToAdmin(page);
        }

        public async Task<AdminPageDto> EditAsync(int actorId, int id, EditPageDto dto, CancellationToken cancellationToken = default)
        {
            var page = await _context.Pages.FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
                ?? throw new NotFoundException("صفحه موردنظر یافت نشد.");
            var title = Clean(dto.Title, 150) ?? throw new ArgumentException("عنوان صفحه الزامی است.");
            var slug = ValidateSlug(dto.Slug);
            if (ReservedSlugs.Contains(slug) && (page.Type == "CUSTOM" || slug != page.Slug)) throw new ArgumentException("این نشانی برای مسیرهای اصلی فروشگاه رزرو شده است.");
            await ValidateOgImageAsync(dto.OgImageMediaId, cancellationToken);
            if (await _context.Pages.AnyAsync(p => p.Slug == slug && p.Id != id, cancellationToken))
                throw new ConflictException("این نشانی قبلاً استفاده شده است.");
            page.Title = title;
            page.Slug = slug;
            page.MetaTitle = Clean(dto.MetaTitle, 200);
            page.MetaDescription = Clean(dto.MetaDescription, 320);
            page.MetaKeywords = Clean(dto.MetaKeywords, 500);
            page.OgImageMediaId = dto.OgImageMediaId;
            page.IsActive = dto.IsActive;
            page.ShowInHeader = dto.ShowInHeader;
            page.ShowInFooter = dto.ShowInFooter;
            page.MenuOrder = dto.MenuOrder;
            if (page.Type == "CUSTOM")
            {
                var content = HtmlContentSanitizer.Clean(dto.Content);
                if (string.IsNullOrWhiteSpace(content)) throw new ArgumentException("محتوای صفحه الزامی است.");
                await ValidateContentMediaAsync(content, cancellationToken);
                page.Content = content;
            }
            else
            {
                page.Content = null;
            }
            page.UpdatedAt = DateTime.UtcNow;
            page.UpdatedByUserId = actorId;
            await _context.SaveChangesAsync(cancellationToken);
            return ToAdmin(page);
        }

        public async Task<AdminPageDto> SetActiveAsync(int actorId, int id, bool isActive, CancellationToken cancellationToken = default)
        {
            var page = await _context.Pages.FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
                ?? throw new NotFoundException("صفحه موردنظر یافت نشد.");
            page.IsActive = isActive;
            page.UpdatedAt = DateTime.UtcNow;
            page.UpdatedByUserId = actorId;
            await _context.SaveChangesAsync(cancellationToken);
            return ToAdmin(page);
        }

        public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            var page = await _context.Pages.FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
                ?? throw new NotFoundException("صفحه موردنظر یافت نشد.");
            if (page.Type == "SYSTEM" || page.SystemKey != null)
                throw new ForbiddenException("صفحات سیستمی قابل حذف نیستند.");
            _context.Pages.Remove(page);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<AdminPageDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var page = await _context.Pages.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
                ?? throw new NotFoundException("صفحه موردنظر یافت نشد.");
            return ToAdmin(page);
        }

        public async Task<PublicPageDto> GetPublicAsync(string slug, CancellationToken cancellationToken = default)
        {
            var page = await _context.Pages.AsNoTracking()
                .FirstOrDefaultAsync(p => p.Slug == slug && p.IsActive, cancellationToken)
                ?? throw new NotFoundException("صفحه موردنظر یافت نشد یا غیرفعال است.");
            return new PublicPageDto
            {
                Slug = page.Slug, Title = page.Title, Type = page.Type, SystemKey = page.SystemKey,
                Content = page.Type == "CUSTOM" ? HtmlContentSanitizer.ResolveMedia(HtmlContentSanitizer.Clean(page.Content)) : null,
                MetaTitle = page.MetaTitle, MetaDescription = page.MetaDescription, MetaKeywords = page.MetaKeywords,
                OgImageUrl = page.OgImageMediaId.HasValue ? $"/api/media/{page.OgImageMediaId.Value}/file" : null,
                UpdatedAt = page.UpdatedAt ?? page.CreatedAt
            };
        }


        public async Task<PublicPageDto> GetSystemPublicAsync(string systemKey, CancellationToken cancellationToken = default)
        {
            var key = systemKey.Trim().ToLowerInvariant();
            var page = await _context.Pages.AsNoTracking()
                .FirstOrDefaultAsync(p => p.SystemKey == key && p.Type == "SYSTEM" && p.IsActive, cancellationToken)
                ?? throw new NotFoundException("صفحه سیستمی موردنظر یافت نشد یا غیرفعال است.");
            return new PublicPageDto
            {
                Slug = page.Slug, Title = page.Title, Type = page.Type, SystemKey = page.SystemKey,
                Content = null, MetaTitle = page.MetaTitle, MetaDescription = page.MetaDescription,
                MetaKeywords = page.MetaKeywords,
                OgImageUrl = page.OgImageMediaId.HasValue ? $"/api/media/{page.OgImageMediaId.Value}/file" : null,
                UpdatedAt = page.UpdatedAt ?? page.CreatedAt
            };
        }

        public Task<List<PageSlugDto>> GetPublishedSlugsAsync(CancellationToken cancellationToken = default) =>
            _context.Pages.AsNoTracking().Where(p => p.IsActive)
                .OrderBy(p => p.Slug).Select(p => new PageSlugDto { Slug = p.Slug, UpdatedAt = p.UpdatedAt ?? p.CreatedAt })
                .ToListAsync(cancellationToken);

        public Task<List<PageMenuItemDto>> GetMenuAsync(CancellationToken cancellationToken = default) =>
            _context.Pages.AsNoTracking().Where(p => p.IsActive && p.Type == "CUSTOM" && (p.ShowInHeader || p.ShowInFooter))
                .OrderBy(p => p.MenuOrder).ThenBy(p => p.Title)
                .Select(p => new PageMenuItemDto
                {
                    Slug = p.Slug, Title = p.Title, ShowInHeader = p.ShowInHeader,
                    ShowInFooter = p.ShowInFooter, MenuOrder = p.MenuOrder
                }).ToListAsync(cancellationToken);

        public PageConfigDto GetConfig() => new() { ReservedSlugs = ["home", "products", "blog", "brands", "categories", "account", "cart", "checkout", "login", "register", "access-denied", "admin", "payment"] };
    }
}