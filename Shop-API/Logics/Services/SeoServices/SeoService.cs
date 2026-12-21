using Microsoft.EntityFrameworkCore;
using Shop_API.Constants;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.DTOs.SeoDTOs;
using Shop_API.Data;
using Shop_API.Exceptions;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.ProductHelpers;
using Shop_API.Logics.IServices.IAuthServices;
using Shop_API.Logics.IServices.ISeoServices;

namespace Shop_API.Logics.Services.SeoServices
{
    public class SeoService : ISeoService
    {
        private const string NotFoundMessage = "مورد درخواستی یافت نشد.";
        private const string ForbiddenMessage = "شما مجوز انجام این کار را ندارید.";
        private const string OwnOnlyMessage = "فقط می‌توانید مطالب خودتان را ببینید و ویرایش کنید.";
        private const string VersionRequiredMessage = "نسخه‌ی رکورد (rowVersion) الزامی است.";
        private const string CanonicalMessage = "آدرس canonical باید یک آدرس کامل با http یا https یا مسیری که با / شروع می‌شود باشد.";

        private readonly AppDbContext _context;
        private readonly ICurrentUser _currentUser;

        public SeoService(AppDbContext context, ICurrentUser currentUser)
        {
            _context = context;
            _currentUser = currentUser;
        }

        private sealed class Row
        {
            public int Id { get; init; }

            public string Name { get; init; } = null!;

            public string Slug { get; init; } = null!;

            public string? MetaTitle { get; init; }

            public string? MetaDescription { get; init; }

            public string? CanonicalUrl { get; init; }

            public bool NoIndex { get; init; }

            public byte[]? RowVersion { get; init; }

            public int? AuthorUserId { get; init; }

            public string? CoverAlt { get; init; }
        }

        private static string ReadPermission(SeoTarget target) => target switch
        {
            SeoTarget.Product => Permissions.Products.View + "|" + Permissions.Seo.Manage,
            SeoTarget.Brand => Permissions.BrandRead,
            SeoTarget.Category => Permissions.CategoryRead,
            SeoTarget.BlogPost => Permissions.BlogAny,
            _ => Permissions.BlogTaxonomyRead
        };

        private static string WritePermission(SeoTarget target) => target switch
        {
            SeoTarget.Product => Permissions.Seo.Manage + "|" + Permissions.Products.Edit,
            SeoTarget.Brand => Permissions.Seo.Manage + "|" + Permissions.Brands.Manage,
            SeoTarget.Category => Permissions.Seo.Manage + "|" + Permissions.Categories.Manage,
            SeoTarget.BlogPost => Permissions.Seo.Manage + "|" + Permissions.Blog.Write + "|" + Permissions.Blog.ManageAll,
            _ => Permissions.Seo.Manage + "|" + Permissions.Blog.Categories
        };

        private IQueryable<Row> Query(SeoTarget target) => target switch
        {
            SeoTarget.Product => _context.Products.AsNoTracking().Select(x => new Row { Id = x.Id, Name = x.Name, Slug = x.Slug, MetaTitle = x.MetaTitle, MetaDescription = x.MetaDescription, CanonicalUrl = x.CanonicalUrl, NoIndex = x.NoIndex, RowVersion = x.RowVersion }),
            SeoTarget.Brand => _context.Brands.AsNoTracking().Select(x => new Row { Id = x.Id, Name = x.Name, Slug = x.Slug, MetaTitle = x.MetaTitle, MetaDescription = x.MetaDescription, CanonicalUrl = x.CanonicalUrl, NoIndex = x.NoIndex, RowVersion = x.RowVersion }),
            SeoTarget.Category => _context.Categories.AsNoTracking().Select(x => new Row { Id = x.Id, Name = x.Name, Slug = x.Slug, MetaTitle = x.MetaTitle, MetaDescription = x.MetaDescription, CanonicalUrl = x.CanonicalUrl, NoIndex = x.NoIndex, RowVersion = x.RowVersion }),
            SeoTarget.BlogPost => _context.BlogPosts.AsNoTracking().Where(x => x.DeletedAt == null).Select(x => new Row { Id = x.Id, Name = x.Title, Slug = x.Slug, MetaTitle = x.MetaTitle, MetaDescription = x.MetaDescription, CanonicalUrl = x.CanonicalUrl, NoIndex = x.NoIndex, RowVersion = x.RowVersion, AuthorUserId = x.AuthorUserId, CoverAlt = x.CoverAlt }),
            SeoTarget.BlogCategory => _context.BlogCategories.AsNoTracking().Select(x => new Row { Id = x.Id, Name = x.Name, Slug = x.Slug, MetaTitle = x.MetaTitle, MetaDescription = x.MetaDescription, CanonicalUrl = x.CanonicalUrl, NoIndex = x.NoIndex, RowVersion = x.RowVersion }),
            SeoTarget.BlogTag => _context.BlogTags.AsNoTracking().Select(x => new Row { Id = x.Id, Name = x.Name, Slug = x.Slug, MetaTitle = x.MetaTitle, MetaDescription = x.MetaDescription, CanonicalUrl = x.CanonicalUrl, NoIndex = x.NoIndex }),
            _ => throw new ArgumentException("نوع مورد نامعتبر است.")
        };

        private async Task EnsureReadAsync(SeoTarget target, CancellationToken cancellationToken)
        {
            if (!await _currentUser.HasPermissionAsync(ReadPermission(target), cancellationToken))
            {
                throw new ForbiddenException(ForbiddenMessage);
            }
        }

        private async Task<bool> SeesAllPostsAsync(CancellationToken cancellationToken)
        {
            return await _currentUser.HasPermissionAsync(Permissions.Seo.Manage + "|" + Permissions.Blog.ManageAll, cancellationToken);
        }

        private static string? Clean(string? value)
        {
            var trimmed = value?.Trim();

            return string.IsNullOrEmpty(trimmed) ? null : trimmed;
        }

        private static string? CleanCanonical(string? value)
        {
            var canonical = Clean(value);

            if (canonical == null)
            {
                return null;
            }

            if (canonical.Any(char.IsWhiteSpace))
            {
                throw new ArgumentException(CanonicalMessage);
            }

            if (canonical.StartsWith('/') && !canonical.StartsWith("//"))
            {
                return canonical;
            }

            if (Uri.TryCreate(canonical, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            {
                return canonical;
            }

            throw new ArgumentException(CanonicalMessage);
        }

        private static SeoDto ToDto(SeoTarget target, Row row) => new()
        {
            Id = row.Id,
            Target = target,
            Name = row.Name,
            Slug = row.Slug,
            MetaTitle = row.MetaTitle,
            MetaDescription = row.MetaDescription,
            CanonicalUrl = row.CanonicalUrl,
            NoIndex = row.NoIndex,
            CoverAlt = row.CoverAlt,
            RowVersion = row.RowVersion
        };

        public async Task<PagedResult<SeoListItemDto>> GetPagedAsync(SeoTarget target, int page, int pageSize, string? search, bool onlyIncomplete, CancellationToken cancellationToken = default)
        {
            await EnsureReadAsync(target, cancellationToken);

            var skip = ShopHelpers.ToSkip(page, pageSize);

            var query = Query(target);

            if (target == SeoTarget.BlogPost && !await SeesAllPostsAsync(cancellationToken))
            {
                var userId = _currentUser.UserId;

                query = query.Where(x => x.AuthorUserId == userId);
            }

            var term = search?.Trim();

            if (!string.IsNullOrEmpty(term))
            {
                query = query.Where(x => x.Name.Contains(term) || x.Slug.Contains(term));
            }

            if (onlyIncomplete)
            {
                query = query.Where(x => x.MetaTitle == null || x.MetaDescription == null);
            }

            var totalCount = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderBy(x => x.Name)
                .ThenBy(x => x.Id)
                .Skip(skip)
                .Take(pageSize)
                .Select(x => new SeoListItemDto
                {
                    Id = x.Id,
                    Name = x.Name,
                    Slug = x.Slug,
                    MetaTitle = x.MetaTitle,
                    MetaDescription = x.MetaDescription,
                    CanonicalUrl = x.CanonicalUrl,
                    NoIndex = x.NoIndex,
                    IsComplete = x.MetaTitle != null && x.MetaDescription != null
                })
                .ToListAsync(cancellationToken);

            return new PagedResult<SeoListItemDto>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        public async Task<SeoDto> GetByIdAsync(SeoTarget target, int id, CancellationToken cancellationToken = default)
        {
            await EnsureReadAsync(target, cancellationToken);

            var row = await Query(target).FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
                ?? throw new NotFoundException(NotFoundMessage);

            if (target == SeoTarget.BlogPost && row.AuthorUserId != _currentUser.UserId && !await SeesAllPostsAsync(cancellationToken))
            {
                throw new ForbiddenException(OwnOnlyMessage);
            }

            return ToDto(target, row);
        }

        public async Task<SeoDto> UpdateAsync(SeoTarget target, int id, SaveSeoDto dto, CancellationToken cancellationToken = default)
        {
            await EnsureReadAsync(target, cancellationToken);

            if (!await _currentUser.HasPermissionAsync(WritePermission(target), cancellationToken))
            {
                throw new ForbiddenException(ForbiddenMessage);
            }

            var metaTitle = Clean(dto.MetaTitle);
            var metaDescription = Clean(dto.MetaDescription);
            var canonical = CleanCanonical(dto.CanonicalUrl);

            if (target != SeoTarget.BlogTag && dto.RowVersion == null)
            {
                throw new ArgumentException(VersionRequiredMessage);
            }

            var now = DateTime.UtcNow;

            switch (target)
            {
                case SeoTarget.Product:
                    await ApplyAsync(_context.Products, id, x => x.RowVersion, (x, v) =>
                    {
                        x.MetaTitle = metaTitle;
                        x.MetaDescription = metaDescription;
                        x.CanonicalUrl = canonical;
                        x.NoIndex = dto.NoIndex;
                        x.UpdatedAt = now;
                    }, dto.RowVersion, cancellationToken);
                    break;

                case SeoTarget.Brand:
                    await ApplyAsync(_context.Brands, id, x => x.RowVersion, (x, v) =>
                    {
                        x.MetaTitle = metaTitle;
                        x.MetaDescription = metaDescription;
                        x.CanonicalUrl = canonical;
                        x.NoIndex = dto.NoIndex;
                        x.UpdatedAt = now;
                    }, dto.RowVersion, cancellationToken);
                    break;

                case SeoTarget.Category:
                    await ApplyAsync(_context.Categories, id, x => x.RowVersion, (x, v) =>
                    {
                        x.MetaTitle = metaTitle;
                        x.MetaDescription = metaDescription;
                        x.CanonicalUrl = canonical;
                        x.NoIndex = dto.NoIndex;
                        x.UpdatedAt = now;
                    }, dto.RowVersion, cancellationToken);
                    break;

                case SeoTarget.BlogPost:
                    await EnsureCanEditPostAsync(id, cancellationToken);

                    await ApplyAsync(_context.BlogPosts, id, x => x.RowVersion, (x, v) =>
                    {
                        x.MetaTitle = metaTitle;
                        x.MetaDescription = metaDescription;
                        x.CanonicalUrl = canonical;
                        x.NoIndex = dto.NoIndex;
                        x.UpdatedAt = now;
                    }, dto.RowVersion, cancellationToken);
                    break;

                case SeoTarget.BlogCategory:
                    await ApplyAsync(_context.BlogCategories, id, x => x.RowVersion, (x, v) =>
                    {
                        x.MetaTitle = metaTitle;
                        x.MetaDescription = metaDescription;
                        x.CanonicalUrl = canonical;
                        x.NoIndex = dto.NoIndex;
                        x.UpdatedAt = now;
                    }, dto.RowVersion, cancellationToken);
                    break;

                case SeoTarget.BlogTag:
                    await ApplyAsync<Models.BlogModels.BlogTag>(_context.BlogTags, id, null, (x, v) =>
                    {
                        x.MetaTitle = metaTitle;
                        x.MetaDescription = metaDescription;
                        x.CanonicalUrl = canonical;
                        x.NoIndex = dto.NoIndex;
                    }, dto.RowVersion, cancellationToken);
                    break;

                default:
                    throw new ArgumentException("نوع مورد نامعتبر است.");
            }

            return await GetByIdAsync(target, id, cancellationToken);
        }

        private async Task EnsureCanWriteAsync(string permission, CancellationToken cancellationToken)
        {
            if (!await _currentUser.HasPermissionAsync(permission, cancellationToken))
            {
                throw new ForbiddenException(ForbiddenMessage);
            }
        }

        private static string? CleanAlt(string? value)
        {
            var trimmed = value?.Trim();

            return string.IsNullOrEmpty(trimmed) ? null : trimmed;
        }

        public async Task UpdateProductImageAltAsync(int imageId, SaveAltDto dto, CancellationToken cancellationToken = default)
        {
            await EnsureCanWriteAsync(WritePermission(SeoTarget.Product), cancellationToken);

            var image = await _context.ProductImages.FirstOrDefaultAsync(i => i.Id == imageId, cancellationToken)
                ?? throw new NotFoundException(NotFoundMessage);

            RowVersionGuard.EnsureCurrent(image.RowVersion, dto.RowVersion);

            image.AltText = CleanAlt(dto.AltText);

            await SaveAsync(cancellationToken);
        }

        public async Task UpdateVariantImageAltAsync(int imageId, SaveAltDto dto, CancellationToken cancellationToken = default)
        {
            await EnsureCanWriteAsync(WritePermission(SeoTarget.Product), cancellationToken);

            var image = await _context.ProductVariantImages.FirstOrDefaultAsync(i => i.Id == imageId, cancellationToken)
                ?? throw new NotFoundException(NotFoundMessage);

            RowVersionGuard.EnsureCurrent(image.RowVersion, dto.RowVersion);

            image.AltText = CleanAlt(dto.AltText);

            await SaveAsync(cancellationToken);
        }

        public async Task UpdateBrandLogoAltAsync(int brandId, SaveAltDto dto, CancellationToken cancellationToken = default)
        {
            await EnsureCanWriteAsync(WritePermission(SeoTarget.Brand), cancellationToken);

            var brand = await _context.Brands.FirstOrDefaultAsync(b => b.Id == brandId, cancellationToken)
                ?? throw new NotFoundException(NotFoundMessage);

            RowVersionGuard.EnsureCurrent(brand.RowVersion, dto.RowVersion);

            if (!brand.LogoMediaId.HasValue)
            {
                throw new ArgumentException("این برند لوگو ندارد.");
            }

            brand.LogoAlt = CleanAlt(dto.AltText);
            brand.UpdatedAt = DateTime.UtcNow;

            await SaveAsync(cancellationToken);
        }

        public async Task UpdateCategoryImageAltAsync(int categoryId, SaveAltDto dto, CancellationToken cancellationToken = default)
        {
            await EnsureCanWriteAsync(WritePermission(SeoTarget.Category), cancellationToken);

            var category = await _context.Categories.FirstOrDefaultAsync(c => c.Id == categoryId, cancellationToken)
                ?? throw new NotFoundException(NotFoundMessage);

            RowVersionGuard.EnsureCurrent(category.RowVersion, dto.RowVersion);

            if (!category.ImageMediaId.HasValue)
            {
                throw new ArgumentException("این دسته‌بندی تصویر ندارد.");
            }

            category.ImageAlt = CleanAlt(dto.AltText);
            category.UpdatedAt = DateTime.UtcNow;

            await SaveAsync(cancellationToken);
        }

        public async Task UpdateBlogCoverAltAsync(int postId, SaveAltDto dto, CancellationToken cancellationToken = default)
        {
            await EnsureCanWriteAsync(WritePermission(SeoTarget.BlogPost), cancellationToken);

            await EnsureCanEditPostAsync(postId, cancellationToken);

            var post = await _context.BlogPosts.FirstOrDefaultAsync(p => p.Id == postId && p.DeletedAt == null, cancellationToken)
                ?? throw new NotFoundException(NotFoundMessage);

            RowVersionGuard.EnsureCurrent(post.RowVersion, dto.RowVersion);

            if (!post.CoverMediaId.HasValue)
            {
                throw new ArgumentException("این مطلب تصویر شاخص ندارد.");
            }

            var alt = CleanAlt(dto.AltText) ?? throw new ArgumentException("متن جایگزین (alt) تصویر شاخص الزامی است.");

            post.CoverAlt = alt;
            post.UpdatedAt = DateTime.UtcNow;

            await SaveAsync(cancellationToken);
        }

        private async Task SaveAsync(CancellationToken cancellationToken)
        {
            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new ConflictException("این مورد بعد از دریافت اطلاعات توسط عملیات دیگری تغییر کرده است. اطلاعات را دوباره دریافت کنید و تغییرات را اعمال کنید.");
            }
        }

        private async Task EnsureCanEditPostAsync(int id, CancellationToken cancellationToken)
        {
            var post = await _context.BlogPosts
                .AsNoTracking()
                .Where(p => p.Id == id && p.DeletedAt == null)
                .Select(p => new { p.AuthorUserId })
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundException(NotFoundMessage);

            if (post.AuthorUserId == _currentUser.UserId)
            {
                return;
            }

            if (!await SeesAllPostsAsync(cancellationToken))
            {
                throw new ForbiddenException(OwnOnlyMessage);
            }
        }

        private async Task ApplyAsync<T>(DbSet<T> set, int id, Func<T, byte[]>? version, Action<T, byte[]?> assign, byte[]? sent, CancellationToken cancellationToken) where T : class
        {
            var entity = await set.FindAsync([id], cancellationToken)
                ?? throw new NotFoundException(NotFoundMessage);

            if (version != null && sent != null)
            {
                RowVersionGuard.EnsureCurrent(version(entity), sent);
            }

            assign(entity, sent);

            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new ConflictException("این مورد بعد از دریافت اطلاعات توسط عملیات دیگری تغییر کرده است. اطلاعات را دوباره دریافت کنید و تغییرات را اعمال کنید.");
            }
        }
    }
}