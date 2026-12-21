using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Shop_API.Constants;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.DTOs.PageDTOs;
using Shop_API.Data;
using Shop_API.Exceptions;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.MediaHelpers;
using Shop_API.Logics.Helpers.PageHelpers;
using Shop_API.Logics.Helpers.ProductHelpers;
using Shop_API.Logics.IServices.IMediaServices;
using Shop_API.Logics.IServices.IPageServices;
using Shop_API.Logics.IServices.IStoreServices;
using Shop_API.Models.BlogModels;
using Shop_API.Models.PageModels;
using System.Text.Json;

namespace Shop_API.Logics.Services.PageServices
{
    public class PageService : IPageService
    {
        private const string NotFoundMessage = "صفحه‌ی مورد نظر یافت نشد.";

        private readonly AppDbContext _context;
        private readonly IMediaService _mediaService;
        private readonly IStoreService _store;

        public PageService(AppDbContext context, IMediaService mediaService, IStoreService store)
        {
            _context = context;
            _mediaService = mediaService;
            _store = store;
        }

        private sealed record Prepared(
            string Title,
            string? SeoTitle,
            string? SeoDescription,
            Guid? OgImageMediaId,
            ProcessedContent Content,
            HashSet<Guid> MediaIds);

        private static string? Clean(string? value, int max, string field)
        {
            var text = value?.Trim();

            if (string.IsNullOrEmpty(text))
            {
                return null;
            }

            if (text.Length > max || text.Any(char.IsControl))
            {
                throw new ArgumentException($"فیلد «{field}» معتبر نیست یا بیش از {max} نویسه است.");
            }

            return text;
        }

        private async Task<Prepared> PrepareAsync(SavePageDto dto, CancellationToken cancellationToken)
        {
            var title = Clean(dto.Title, 150, "عنوان") ?? throw new ArgumentException("عنوان صفحه الزامی است.");

            if (dto.Content.ValueKind is System.Text.Json.JsonValueKind.Undefined or System.Text.Json.JsonValueKind.Null)
            {
                throw new ArgumentException("محتوای صفحه الزامی است.");
            }

            var content = PageContentProcessor.Process(dto.Content);

            await EnsureReferencesAsync(content, cancellationToken);

            var media = new HashSet<Guid>(content.MediaIds);

            if (dto.OgImageMediaId.HasValue)
            {
                media.Add(dto.OgImageMediaId.Value);
            }

            return new Prepared(
                title,
                Clean(dto.SeoTitle, 200, "عنوان سئو"),
                Clean(dto.SeoDescription, 320, "توضیح سئو"),
                dto.OgImageMediaId,
                content,
                media);
        }

        private async Task EnsureReferencesAsync(ProcessedContent content, CancellationToken cancellationToken)
        {
            if (content.ProductIds.Count > 0)
            {
                var ids = content.ProductIds.ToList();

                if (await _context.Products.CountAsync(p => ids.Contains(p.Id), cancellationToken) != ids.Count)
                {
                    throw new ArgumentException("یک یا چند محصول انتخاب‌شده در بلوک‌ها وجود ندارند.");
                }
            }

            if (content.BlogPostIds.Count > 0)
            {
                var ids = content.BlogPostIds.ToList();

                if (await _context.BlogPosts.CountAsync(p => ids.Contains(p.Id) && p.DeletedAt == null, cancellationToken) != ids.Count)
                {
                    throw new ArgumentException("یک یا چند مقاله‌ی انتخاب‌شده در بلوک‌ها وجود ندارند.");
                }
            }

            if (content.BlogCategoryIds.Count > 0)
            {
                var ids = content.BlogCategoryIds.ToList();

                if (await _context.BlogCategories.CountAsync(c => ids.Contains(c.Id), cancellationToken) != ids.Count)
                {
                    throw new ArgumentException("یک یا چند دسته‌بندی وبلاگ انتخاب‌شده در بلوک‌ها وجود ندارند.");
                }
            }

            if (content.CategoryIds.Count > 0)
            {
                var ids = content.CategoryIds.ToList();

                if (await _context.Categories.CountAsync(c => ids.Contains(c.Id), cancellationToken) != ids.Count)
                {
                    throw new ArgumentException("یک یا چند دسته‌بندی انتخاب‌شده در بلوک‌ها وجود ندارند.");
                }
            }
        }

        private async Task EnsureMediaExistsAsync(IEnumerable<Guid> mediaIds, CancellationToken cancellationToken)
        {
            var ids = mediaIds.Distinct().ToList();

            if (ids.Count == 0)
            {
                return;
            }

            var found = await _context.Media.CountAsync(m => ids.Contains(m.Id) && !m.IsDeleting && !m.IsUploading, cancellationToken);

            if (found != ids.Count)
            {
                throw new ArgumentException("یک یا چند تصویر انتخاب‌شده یافت نشد یا در حال پردازش است.");
            }
        }

        private async Task EnsureMediaAsync(IEnumerable<Guid> mediaIds, CancellationToken cancellationToken)
        {
            foreach (var mediaId in mediaIds.Distinct().OrderBy(m => m))
            {
                await MediaLockHelper.EnsureAvailableAsync(_context, mediaId, cancellationToken);
            }
        }

        private Task<bool> SlugTakenAsync(string slug, int exceptId, CancellationToken cancellationToken)
        {
            return _context.Pages.AnyAsync(p => p.Slug == slug && p.Id != exceptId, cancellationToken);
        }

        private async Task LockAsync(int id, CancellationToken cancellationToken)
        {
            var locked = await _context.Database
                .SqlQuery<int>($"SELECT [Id] AS [Value] FROM [Pages] WITH (UPDLOCK, ROWLOCK) WHERE [Id] = {id}")
                .ToListAsync(cancellationToken);

            if (locked.Count == 0)
            {
                throw new NotFoundException(NotFoundMessage);
            }
        }

        private async Task SaveAsync(CancellationToken cancellationToken)
        {
            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException exception) when (exception.GetBaseException() is SqlException { Number: 2601 or 2627 })
            {
                throw new ConflictException("این نشانی (Slug) قبلاً برای صفحه‌ی دیگری استفاده شده است.");
            }
        }

        private async Task<string> ResolveSlugForCreateAsync(string? requested, string title, CancellationToken cancellationToken)
        {
            if (!string.IsNullOrWhiteSpace(requested))
            {
                var slug = PageSlugHelper.RequireValid(requested);

                return PageSlugHelper.EnsureNotTaken(slug, await SlugTakenAsync(slug, 0, cancellationToken));
            }

            var baseSlug = PageSlugHelper.Normalize(title);

            if (baseSlug.Length < PageSlugHelper.MinLength)
            {
                throw new ArgumentException("امکان ساخت نشانی (Slug) از عنوان وجود ندارد. نشانی را دستی وارد کنید.");
            }

            return await SlugHelper.GenerateUniqueAsync(
                null,
                baseSlug,
                async candidate => ReservedSlugs.IsReserved(candidate) || await SlugTakenAsync(candidate, 0, cancellationToken),
                PageSlugHelper.MaxLength);
        }

        public async Task<AdminPageDto> CreateAsync(int actorId, SavePageDto dto, CancellationToken cancellationToken = default)
        {
            var prepared = await PrepareAsync(dto, cancellationToken);

            int id;

            await using (var transaction = await _context.Database.BeginTransactionAsync(cancellationToken))
            {
                await EnsureMediaAsync(prepared.MediaIds, cancellationToken);

                LockedPageGuard.EnsureRichTextOnly(prepared.Content.Json);

                var slug = await ResolveSlugForCreateAsync(dto.Slug, prepared.Title, cancellationToken);

                var page = new Page
                {
                    Slug = slug,
                    Title = prepared.Title,
                    Status = PageStatus.Draft,
                    IsSystem = false,
                    SeoTitle = prepared.SeoTitle,
                    SeoDescription = prepared.SeoDescription,
                    OgImageMediaId = prepared.OgImageMediaId,
                    ContentJson = prepared.Content.Json,
                    ShowInHeader = dto.ShowInHeader,
                    ShowInFooter = dto.ShowInFooter,
                    MenuOrder = dto.MenuOrder,
                    CreatedAt = DateTime.UtcNow,
                    CreatedByUserId = actorId,
                    UpdatedByUserId = actorId,
                    Images = prepared.MediaIds.Select(m => new PageImage { MediaId = m }).ToList()
                };

                _context.Pages.Add(page);

                await SaveAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                id = page.Id;
            }

            return await GetByIdAsync(id, cancellationToken);
        }

        public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            List<Guid> mediaIds;

            await using (var transaction = await _context.Database.BeginTransactionAsync(cancellationToken))
            {
                await LockAsync(id, cancellationToken);

                var page = await _context.Pages.Include(p => p.Images).FirstAsync(p => p.Id == id, cancellationToken);

                if (page.IsSystem)
                {
                    throw new ForbiddenException("صفحه‌های ثابت قابل حذف نیستند.");
                }

                mediaIds = page.Images.Select(i => i.MediaId).ToList();

                _context.Pages.Remove(page);

                await _context.SaveChangesAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);
            }

            if (mediaIds.Count > 0)
            {
                await _mediaService.DeleteIfUnusedAsync(mediaIds);
            }
        }

        public async Task<AdminPageDto> SaveLockedContentAsync(int actorId, int id, SaveLockedPageContentDto dto, CancellationToken cancellationToken = default)
        {
            List<Guid> removed;

            await using (var transaction = await _context.Database.BeginTransactionAsync(cancellationToken))
            {
                await LockAsync(id, cancellationToken);

                var page = await _context.Pages.Include(p => p.Images).FirstAsync(p => p.Id == id, cancellationToken);

                if (!page.IsSystem)
                {
                    throw new ConflictException("این مسیر فقط برای صفحه‌های سیستمی است. صفحه‌های Builder را با PUT api/admin/pages/{id} ذخیره کنید.");
                }

                RowVersionGuard.EnsureCurrent(page.RowVersion, dto.RowVersion);

                var prepared = await PrepareAsync(new SavePageDto
                {
                    Title = page.Title,
                    SeoTitle = dto.SeoTitle,
                    SeoDescription = dto.SeoDescription,
                    OgImageMediaId = dto.OgImageMediaId,
                    Content = dto.Content
                }, cancellationToken);

                LockedPageGuard.EnsureStructureUnchanged(page.ContentJson, prepared.Content.Json);

                var oldMedia = page.Images.Select(i => i.MediaId).ToHashSet();

                await EnsureMediaAsync(prepared.MediaIds.Where(m => !oldMedia.Contains(m)), cancellationToken);

                page.SeoTitle = prepared.SeoTitle;
                page.SeoDescription = prepared.SeoDescription;
                page.OgImageMediaId = prepared.OgImageMediaId;
                page.ContentJson = prepared.Content.Json;
                page.UpdatedAt = DateTime.UtcNow;
                page.UpdatedByUserId = actorId;

                foreach (var image in page.Images.Where(i => !prepared.MediaIds.Contains(i.MediaId)).ToList())
                {
                    page.Images.Remove(image);
                }

                foreach (var mediaId in prepared.MediaIds.Where(m => !oldMedia.Contains(m)))
                {
                    page.Images.Add(new PageImage { MediaId = mediaId });
                }

                await SaveAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                removed = oldMedia.Where(m => !prepared.MediaIds.Contains(m)).ToList();
            }

            if (removed.Count > 0)
            {
                await _mediaService.DeleteIfUnusedAsync(removed);
            }

            return await GetByIdAsync(id, cancellationToken);
        }

        public async Task<AdminPageDto> EditAsync(int actorId, int id, EditPageDto dto, CancellationToken cancellationToken = default)
        {
            var prepared = await PrepareAsync(dto, cancellationToken);

            List<Guid> removed;

            await using (var transaction = await _context.Database.BeginTransactionAsync(cancellationToken))
            {
                await LockAsync(id, cancellationToken);

                var page = await _context.Pages.Include(p => p.Images).FirstAsync(p => p.Id == id, cancellationToken);

                RowVersionGuard.EnsureCurrent(page.RowVersion, dto.RowVersion);

                if (page.IsSystem)
                {
                    LockedPageGuard.EnsureStructureUnchanged(page.ContentJson, prepared.Content.Json);
                }
                else
                {
                    LockedPageGuard.EnsureRichTextOnly(prepared.Content.Json);
                }

                var oldMedia = page.Images.Select(i => i.MediaId).ToHashSet();

                await EnsureMediaAsync(prepared.MediaIds.Where(m => !oldMedia.Contains(m)), cancellationToken);

                if (!string.IsNullOrWhiteSpace(dto.Slug))
                {
                    var slug = PageSlugHelper.Normalize(dto.Slug);

                    if (page.IsSystem)
                    {
                        if (slug != page.Slug)
                        {
                            throw new ArgumentException("نشانی (Slug) صفحه‌های ثابت قابل تغییر نیست.");
                        }
                    }
                    else if (slug != page.Slug)
                    {
                        slug = PageSlugHelper.RequireValid(dto.Slug);

                        PageSlugHelper.EnsureNotTaken(slug, await SlugTakenAsync(slug, id, cancellationToken));

                        page.Slug = slug;
                    }
                }

                page.Title = prepared.Title;
                page.SeoTitle = prepared.SeoTitle;
                page.SeoDescription = prepared.SeoDescription;
                page.OgImageMediaId = prepared.OgImageMediaId;
                page.ContentJson = prepared.Content.Json;
                page.ShowInHeader = dto.ShowInHeader;
                page.ShowInFooter = dto.ShowInFooter;
                page.MenuOrder = dto.MenuOrder;
                page.UpdatedAt = DateTime.UtcNow;
                page.UpdatedByUserId = actorId;

                foreach (var image in page.Images.Where(i => !prepared.MediaIds.Contains(i.MediaId)).ToList())
                {
                    page.Images.Remove(image);
                }

                foreach (var mediaId in prepared.MediaIds.Where(m => !oldMedia.Contains(m)))
                {
                    page.Images.Add(new PageImage { MediaId = mediaId });
                }

                await SaveAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                removed = oldMedia.Where(m => !prepared.MediaIds.Contains(m)).ToList();
            }

            if (removed.Count > 0)
            {
                await _mediaService.DeleteIfUnusedAsync(removed);
            }

            return await GetByIdAsync(id, cancellationToken);
        }

        public async Task<AdminPageDto> SetPublishedAsync(int actorId, int id, bool publish, byte[]? rowVersion, CancellationToken cancellationToken = default)
        {
            await using (var transaction = await _context.Database.BeginTransactionAsync(cancellationToken))
            {
                await LockAsync(id, cancellationToken);

                var page = await _context.Pages.FirstAsync(p => p.Id == id, cancellationToken);

                if (rowVersion != null)
                {
                    RowVersionGuard.EnsureCurrent(page.RowVersion, rowVersion);
                }

                if (!publish && page.IsSystem)
                {
                    throw new ForbiddenException("صفحه‌های سیستمی همیشه منتشر می‌مانند و نمی‌توان انتشارشان را لغو کرد.");
                }

                var now = DateTime.UtcNow;

                if (publish)
                {
                    using var stored = JsonDocument.Parse(page.ContentJson);

                    var content = PageContentProcessor.Process(stored.RootElement);

                    await EnsureReferencesAsync(content, cancellationToken);

                    var mediaToCheck = content.MediaIds.ToList();

                    if (page.OgImageMediaId.HasValue)
                    {
                        mediaToCheck.Add(page.OgImageMediaId.Value);
                    }

                    await EnsureMediaExistsAsync(mediaToCheck, cancellationToken);

                    page.Status = PageStatus.Published;

                    page.PublishedAt ??= now;
                }
                else
                {
                    page.Status = PageStatus.Draft;
                }

                page.UpdatedAt = now;
                page.UpdatedByUserId = actorId;

                await SaveAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);
            }

            return await GetByIdAsync(id, cancellationToken);
        }

        public async Task<PagedResult<AdminPageListDto>> GetPagedAsync(int page, int pageSize, string? search, string? status, string? kind, CancellationToken cancellationToken = default)
        {
            var skip = ShopHelpers.ToSkip(page, pageSize);

            var query = _context.Pages.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(status))
            {
                if (!Enum.TryParse<PageStatus>(status.Trim(), true, out var parsed) || !Enum.IsDefined(parsed))
                {
                    throw new ArgumentException("وضعیت باید draft یا published باشد.");
                }

                query = query.Where(p => p.Status == parsed);
            }

            if (!string.IsNullOrWhiteSpace(kind))
            {
                var value = kind.Trim().ToLowerInvariant();

                if (value is not ("builder" or "locked"))
                {
                    throw new ArgumentException("نوع صفحه باید builder یا locked باشد.");
                }

                var locked = value == "locked";

                query = query.Where(p => p.IsSystem == locked);
            }

            var term = search?.Trim();

            if (!string.IsNullOrEmpty(term))
            {
                query = query.Where(p => p.Title.Contains(term) || p.Slug.Contains(term));
            }

            var totalCount = await query.CountAsync(cancellationToken);

            var rows = await query
                .OrderByDescending(p => p.IsSystem)
                .ThenBy(p => p.IsSystem ? p.MenuOrder : 0)
                .ThenByDescending(p => p.UpdatedAt ?? p.CreatedAt)
                .ThenByDescending(p => p.Id)
                .Skip(skip)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return new PagedResult<AdminPageListDto>
            {
                Items = rows.Select(ToListDto).ToList(),
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        private static AdminPageListDto ToListDto(Page p) => new()
        {
            Id = p.Id,
            Slug = p.Slug,
            Title = p.Title,
            Status = p.Status == PageStatus.Published ? "published" : "draft",
            IsSystem = p.IsSystem,
            Kind = p.IsSystem ? "locked" : "builder",
            Capabilities = LockedPageGuard.Capabilities(p.IsSystem),
            PublishedAt = p.PublishedAt,
            ShowInHeader = p.ShowInHeader,
            ShowInFooter = p.ShowInFooter,
            MenuOrder = p.MenuOrder,
            CreatedAt = p.CreatedAt,
            UpdatedAt = p.UpdatedAt
        };

        public async Task<AdminPageDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var row = await _context.Pages
                .AsNoTracking()
                .Where(p => p.Id == id)
                .Select(p => new
                {
                    Page = p,
                    UpdatedByName = _context.Users.Where(u => u.Id == p.UpdatedByUserId).Select(u => u.FullName).FirstOrDefault()
                })
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundException(NotFoundMessage);

            var entity = row.Page;

            return new AdminPageDto
            {
                Id = entity.Id,
                Slug = entity.Slug,
                Title = entity.Title,
                Status = entity.Status == PageStatus.Published ? "published" : "draft",
                IsSystem = entity.IsSystem,
                Kind = entity.IsSystem ? "locked" : "builder",
                Capabilities = LockedPageGuard.Capabilities(entity.IsSystem),
                PublishedAt = entity.PublishedAt,
                ShowInHeader = entity.ShowInHeader,
                ShowInFooter = entity.ShowInFooter,
                MenuOrder = entity.MenuOrder,
                CreatedAt = entity.CreatedAt,
                UpdatedAt = entity.UpdatedAt,
                SeoTitle = entity.SeoTitle,
                SeoDescription = entity.SeoDescription,
                OgImageMediaId = entity.OgImageMediaId,
                OgImageUrl = entity.OgImageMediaId.HasValue ? PageContentProcessor.MediaUrl(entity.OgImageMediaId.Value) : null,
                Content = await RenderAsync(entity.ContentJson, cancellationToken),
                UpdatedByUserId = entity.UpdatedByUserId,
                UpdatedByName = row.UpdatedByName,
                RowVersion = entity.RowVersion
            };
        }

        private async Task<JsonElement> RenderAsync(string storedJson, CancellationToken cancellationToken)
        {
            var document = PageContentProcessor.ParseStored(storedJson);

            return await FinishRenderAsync(document, cancellationToken);
        }

        private async Task<JsonElement> FinishRenderAsync(PageDocument document, CancellationToken cancellationToken)
        {
            var now = DateTime.UtcNow;

            foreach (var block in PageContentProcessor.AllBlocks(document).OfType<CategoryListBlock>())
            {
                var props = block.Props;

                var cats = await _store.GetBlockCategoriesAsync(props.Mode == CategoryListMode.Featured ? "featured" : "roots", props.CategoryIds, props.Count, cancellationToken);

                props.Categories = cats.Select(c => new CategoryCard
                {
                    Id = c.Id,
                    Name = c.Name,
                    Slug = c.Slug,
                    ImageUrl = c.ImageMediaId.HasValue ? PageContentProcessor.MediaUrl(c.ImageMediaId.Value) + "?thumbnail=true" : null,
                    ImageAlt = c.ImageAlt,
                    ProductCount = c.ProductCount
                }).ToList();
            }

            foreach (var block in PageContentProcessor.AllBlocks(document).OfType<BlogPostListBlock>())
            {
                var props = block.Props;

                var query = _context.BlogPosts.AsNoTracking().Where(p => p.DeletedAt == null && p.Status == BlogPostStatus.Published && p.PublishedAt <= now);

                if (props.Mode == BlogPostListMode.Featured)
                {
                    var ids = props.PostIds;

                    query = query.Where(p => ids.Contains(p.Id));
                }
                else if (props.Mode == BlogPostListMode.Category)
                {
                    var categoryId = props.CategoryId;

                    query = query.Where(p => p.CategoryId == categoryId);
                }

                var rows = await query
                    .OrderByDescending(p => p.PublishedAt)
                    .ThenByDescending(p => p.Id)
                    .Take(props.Mode == BlogPostListMode.Featured ? 24 : props.Count)
                    .Select(p => new
                    {
                        p.Id,
                        p.Title,
                        p.Slug,
                        p.Summary,
                        p.CoverMediaId,
                        p.CoverAlt,
                        CategoryName = p.Category != null ? p.Category.Name : null,
                        CategorySlug = p.Category != null ? p.Category.Slug : null,
                        p.PublishedAt
                    })
                    .ToListAsync(cancellationToken);

                if (props.Mode == BlogPostListMode.Featured)
                {
                    rows = props.PostIds.Select(id => rows.FirstOrDefault(r => r.Id == id)).Where(r => r != null).Select(r => r!).ToList();
                }

                props.Posts = rows.Select(r => new BlogPostCard
                {
                    Id = r.Id,
                    Title = r.Title,
                    Slug = r.Slug,
                    Summary = r.Summary,
                    CoverUrl = r.CoverMediaId.HasValue ? PageContentProcessor.MediaUrl(r.CoverMediaId.Value) + "?thumbnail=true" : null,
                    CoverAlt = r.CoverAlt,
                    CategoryName = r.CategoryName,
                    CategorySlug = r.CategorySlug,
                    PublishedAt = r.PublishedAt
                }).ToList();
            }

            foreach (var block in PageContentProcessor.AllBlocks(document).OfType<ProductListBlock>())
            {
                var props = block.Props;

                var cards = await _store.GetBlockProductsAsync(
                    props.Mode.ToString().ToLowerInvariant(),
                    props.ProductIds,
                    props.CategoryId,
                    props.Count,
                    cancellationToken);

                props.Products = cards.Select(c => new PageProductCard
                {
                    Id = c.Id,
                    Name = c.Name,
                    Slug = c.Slug,
                    Type = c.Type.ToString().ToLowerInvariant(),
                    BrandName = c.BrandName,
                    BrandSlug = c.BrandSlug,
                    MinPrice = c.MinPrice,
                    MaxPrice = c.MaxPrice,
                    InStock = c.InStock,
                    ImageUrl = c.ImageMediaId.HasValue ? PageContentProcessor.MediaUrl(c.ImageMediaId.Value) + "?thumbnail=true" : null,
                    ImageAlt = c.ImageAlt
                }).ToList();
            }

            return PageContentProcessor.ToElement(document);
        }

        public async Task<PublicPageDto> PreviewAsync(SavePageDto dto, CancellationToken cancellationToken = default)
        {
            var prepared = await PrepareAsync(dto, cancellationToken);

            await EnsureMediaExistsAsync(prepared.MediaIds, cancellationToken);

            var normalized = PageSlugHelper.Normalize(dto.Slug);

            var stored = normalized.Length == 0 ? null : await _context.Pages.AsNoTracking()
                .Where(p => p.Slug == normalized)
                .Select(p => new { p.IsSystem, p.ContentJson })
                .FirstOrDefaultAsync(cancellationToken);

            if (stored is { IsSystem: true })
            {
                LockedPageGuard.EnsureStructureUnchanged(stored.ContentJson, prepared.Content.Json);
            }
            else
            {
                LockedPageGuard.EnsureRichTextOnly(prepared.Content.Json);
            }

            var document = PageContentProcessor.ParseStored(prepared.Content.Json);

            return new PublicPageDto
            {
                Slug = normalized.Length > 0 ? normalized : "preview",
                Title = prepared.Title,
                SeoTitle = prepared.SeoTitle,
                SeoDescription = prepared.SeoDescription,
                OgImageUrl = prepared.OgImageMediaId.HasValue ? PageContentProcessor.MediaUrl(prepared.OgImageMediaId.Value) : null,
                PublishedAt = null,
                UpdatedAt = DateTime.UtcNow,
                Content = await FinishRenderAsync(document, cancellationToken)
            };
        }

        public async Task<PublicPageResultDto> GetPublicAsync(string slug, string? ifNoneMatch, CancellationToken cancellationToken = default)
        {
            var normalized = PageSlugHelper.Normalize(slug);

            var stamp = await _context.Pages
                .AsNoTracking()
                .Where(p => p.Slug == normalized && p.Status == PageStatus.Published)
                .Select(p => new { p.Id, Updated = p.UpdatedAt ?? p.CreatedAt })
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundException(NotFoundMessage);

            var etag = $"W/\"p{stamp.Id}-{stamp.Updated.Ticks}\"";

            if (!string.IsNullOrEmpty(ifNoneMatch)
                && ifNoneMatch.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Contains(etag))
            {
                return new PublicPageResultDto { ETag = etag, NotModified = true };
            }

            var page = await _context.Pages
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == stamp.Id && p.Status == PageStatus.Published, cancellationToken)
                ?? throw new NotFoundException(NotFoundMessage);

            return new PublicPageResultDto
            {
                ETag = etag,
                Page = new PublicPageDto
                {
                    Slug = page.Slug,
                    Title = page.Title,
                    SeoTitle = page.SeoTitle,
                    SeoDescription = page.SeoDescription,
                    OgImageUrl = page.OgImageMediaId.HasValue ? PageContentProcessor.MediaUrl(page.OgImageMediaId.Value) : null,
                    PublishedAt = page.PublishedAt,
                    UpdatedAt = page.UpdatedAt ?? page.CreatedAt,
                    Content = await RenderAsync(page.ContentJson, cancellationToken)
                }
            };
        }

        public async Task<List<PageSlugDto>> GetPublishedSlugsAsync(CancellationToken cancellationToken = default)
        {
            return await _context.Pages
                .AsNoTracking()
                .Where(p => p.Status == PageStatus.Published && !p.IsSystem)
                .OrderBy(p => p.Slug)
                .Select(p => new PageSlugDto { Slug = p.Slug, UpdatedAt = p.UpdatedAt ?? p.CreatedAt })
                .ToListAsync(cancellationToken);
        }

        public async Task<List<PageMenuItemDto>> GetMenuAsync(CancellationToken cancellationToken = default)
        {
            return await _context.Pages
                .AsNoTracking()
                .Where(p => p.Status == PageStatus.Published && !p.IsSystem && (p.ShowInHeader || p.ShowInFooter))
                .OrderBy(p => p.MenuOrder)
                .ThenBy(p => p.Title)
                .Select(p => new PageMenuItemDto
                {
                    Slug = p.Slug,
                    Title = p.Title,
                    ShowInHeader = p.ShowInHeader,
                    ShowInFooter = p.ShowInFooter,
                    MenuOrder = p.MenuOrder
                })
                .ToListAsync(cancellationToken);
        }

        public PageConfigDto GetConfig() => new()
        {
            ReservedSlugs = ReservedSlugs.All,
            BlockTypes = PageContentProcessor.BlockTypes,
            AllowedClasses = EditorOptions.AllowedClasses,
            Palette = EditorOptions.Palette,
            Icons = EditorOptions.Icons,
            StyleTokens = new Dictionary<string, IReadOnlyList<string>>
            {
                ["spacing"] = EditorOptions.Spacing,
                ["radius"] = EditorOptions.Radius,
                ["shadow"] = EditorOptions.Shadow,
                ["borderWidth"] = EditorOptions.BorderWidth,
                ["borderStyle"] = EditorOptions.BorderStyle,
                ["contentWidth"] = EditorOptions.ContentWidth,
                ["textAlign"] = EditorOptions.TextAlign,
                ["verticalAlign"] = EditorOptions.VerticalAlign,
                ["stackOn"] = EditorOptions.StackOn,
                ["overlay"] = EditorOptions.Overlay,
                ["direction"] = EditorOptions.Direction,
                ["wrap"] = EditorOptions.Wrap,
                ["justifyContent"] = EditorOptions.JustifyContent,
                ["alignItems"] = EditorOptions.AlignItems,
                ["alignContent"] = EditorOptions.AlignContent,
                ["alignSelf"] = EditorOptions.AlignSelf,
                ["sizeUnits"] = EditorOptions.SizeUnits
            },
            MinColumns = PageContentProcessor.MinColumns,
            MaxColumns = PageContentProcessor.MaxColumns,
            MaxBlocksPerColumn = PageContentProcessor.MaxChildren,
            MaxBlocksPerContainer = PageContentProcessor.MaxChildren,
            LayoutBlockTypes = PageContentProcessor.LayoutBlockTypes,
            NestedBlockTypes = PageContentProcessor.NestedBlockTypes,
            MaxLayoutDepth = PageContentProcessor.MaxLayoutDepth,
            MaxChildren = PageContentProcessor.MaxChildren,
            MaxColumnSpan = PageContentProcessor.MaxColumnSpan,
            MaxBlocks = PageContentProcessor.MaxBlocks,
            MaxContentBytes = PageContentProcessor.MaxBytes
        };
    }
}
