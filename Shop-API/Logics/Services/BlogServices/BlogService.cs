using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Shop_API.Constants;
using Shop_API.DTOs.BlogDTOs;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.Data;
using Shop_API.Exceptions;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.MediaHelpers;
using Shop_API.Logics.Helpers.ProductHelpers;
using Shop_API.Logics.IServices.IAnalyticsServices;
using Shop_API.Logics.IServices.IAuthServices;
using Shop_API.Logics.IServices.IBlogServices;
using Shop_API.Logics.IServices.IMediaServices;
using Shop_API.Models.AnalyticsModels;
using Shop_API.Models.BlogModels;
using System.Linq.Expressions;
using System.Text.RegularExpressions;

namespace Shop_API.Logics.Services.BlogServices
{
    public class BlogService : IBlogService
    {
        private const int SlugMaxLength = 200;
        private const int MaxBodyImages = 50;
        private const int MaxBodyProducts = 10;
        private const int MaxTags = 10;
        private const int RelatedCount = 4;
        private const string NotFoundMessage = "مطلب مورد نظر یافت نشد.";
        private const string MediaDeletedMessage = "تصویر انتخاب‌شده هم‌زمان حذف شد. لطفاً دوباره تلاش کنید.";
        private const string TrashedMessage = "این مطلب در سطل زباله است. ابتدا آن را بازیابی کنید.";
        private const string OwnOnlyMessage = "شما فقط به مطالب خودتان دسترسی دارید.";

        private static readonly HashSet<string> ReservedSlugs = ["categories", "tags"];

        private static readonly TimeSpan ViewWindow = TimeSpan.FromMinutes(30);

        private readonly AppDbContext _context;
        private readonly IMediaService _mediaService;
        private readonly IUserAccessService _access;
        private readonly IMemoryCache _cache;
        private readonly IPageViewService _pageViews;

        public BlogService(AppDbContext context, IMediaService mediaService, IUserAccessService access, IMemoryCache cache, IPageViewService pageViews)
        {
            _pageViews = pageViews;
            _context = context;
            _mediaService = mediaService;
            _access = access;
            _cache = cache;
        }

        private sealed record Prepared(
            string Title,
            string? Summary,
            string Content,
            List<Guid> Images,
            List<int> ProductIds,
            string PlainText,
            string? CoverAlt,
            string? MetaTitle,
            string? MetaDescription,
            List<(string Name, string Slug)> Tags);

        private static List<Guid> ExtractImages(string content)
        {
            var ids = HtmlContentSanitizer.ExtractMediaIds(content);

            if (ids.Count > MaxBodyImages)
            {
                throw new ArgumentException($"تعداد تصاویر داخل متن نباید بیشتر از {MaxBodyImages} باشد.");
            }

            return ids;
        }

        private static List<int> ExtractProducts(string content)
        {
            var ids = HtmlContentSanitizer.ExtractProductIds(content);

            if (ids.Count > MaxBodyProducts)
            {
                throw new ArgumentException($"تعداد محصولات داخل متن نباید بیشتر از {MaxBodyProducts} باشد.");
            }

            return ids;
        }

        private static List<(string Name, string Slug)> NormalizeTags(IEnumerable<string>? names)
        {
            var result = new List<(string Name, string Slug)>();

            foreach (var raw in names ?? [])
            {
                var name = Regex.Replace(raw?.Trim() ?? string.Empty, @"\s+", " ");

                if (name.Length == 0)
                {
                    continue;
                }

                if (name.Length > 40)
                {
                    throw new ArgumentException("نام هر تگ نباید بیشتر از ۴۰ کاراکتر باشد.");
                }

                var slug = SlugHelper.ToSlug(name, 60);

                if (slug.Length == 0)
                {
                    throw new ArgumentException("نام یکی از تگ‌ها معتبر نیست.");
                }

                if (result.Any(t => t.Slug == slug))
                {
                    continue;
                }

                result.Add((name, slug));
            }

            if (result.Count > MaxTags)
            {
                throw new ArgumentException($"حداکثر {MaxTags} تگ مجاز است.");
            }

            return result;
        }

        private async Task<bool> HasPermissionAsync(int actorId, string permission, CancellationToken cancellationToken)
        {
            var access = await _access.GetAsync(actorId, cancellationToken);

            return access is { IsActive: true } && access.Permissions.Contains(permission);
        }

        private async Task<bool> CanViewAllAsync(int actorId, CancellationToken cancellationToken)
        {
            return await HasPermissionAsync(actorId, Permissions.Blog.ManageAll, cancellationToken)
                || await HasPermissionAsync(actorId, Permissions.Seo.Manage, cancellationToken);
        }

        private async Task EnsureCanModifyAsync(BlogPost post, int actorId, CancellationToken cancellationToken)
        {
            if (post.AuthorUserId == actorId)
            {
                return;
            }

            if (await HasPermissionAsync(actorId, Permissions.Blog.ManageAll, cancellationToken))
            {
                return;
            }

            throw new ForbiddenException(OwnOnlyMessage);
        }

        private async Task<bool> SlugTakenAsync(string candidate, int exceptPostId, CancellationToken cancellationToken)
        {
            if (ReservedSlugs.Contains(candidate))
            {
                return true;
            }

            return await _context.BlogPosts.AnyAsync(p => p.Slug == candidate && p.Id != exceptPostId, cancellationToken)
                || await _context.BlogPostSlugs.AnyAsync(s => s.Slug == candidate && s.BlogPostId != exceptPostId, cancellationToken);
        }

        private async Task LockAsync(int id, CancellationToken cancellationToken)
        {
            var locked = await _context.Database
                .SqlQuery<int>($"SELECT [Id] AS [Value] FROM [BlogPosts] WITH (UPDLOCK, ROWLOCK) WHERE [Id] = {id}")
                .ToListAsync(cancellationToken);

            if (locked.Count == 0)
            {
                throw new NotFoundException(NotFoundMessage);
            }
        }

        private async Task<BlogPost> LoadForUpdateAsync(int id, CancellationToken cancellationToken)
        {
            await LockAsync(id, cancellationToken);

            return await _context.BlogPosts
                .Include(p => p.Images)
                .Include(p => p.Tags)
                .Include(p => p.ProductLinks)
                .FirstAsync(p => p.Id == id, cancellationToken);
        }

        private async Task EnsureMediaAsync(IEnumerable<Guid> mediaIds, CancellationToken cancellationToken)
        {
            foreach (var mediaId in mediaIds.Distinct().OrderBy(m => m))
            {
                await MediaLockHelper.EnsureAvailableAsync(_context, mediaId, cancellationToken);
            }
        }

        private async Task EnsureReferencesAsync(int? categoryId, List<int> productIds, CancellationToken cancellationToken)
        {
            if (categoryId.HasValue && !await _context.BlogCategories.AnyAsync(c => c.Id == categoryId.Value, cancellationToken))
            {
                throw new ArgumentException("دسته‌بندی انتخاب‌شده وجود ندارد.");
            }

            if (productIds.Count > 0)
            {
                var found = await _context.Products.CountAsync(p => productIds.Contains(p.Id), cancellationToken);

                if (found != productIds.Count)
                {
                    throw new ArgumentException("یک یا چند محصول داخل متن وجود ندارند.");
                }
            }
        }

        private async Task<List<BlogTag>> ResolveTagsAsync(List<(string Name, string Slug)> wanted, CancellationToken cancellationToken)
        {
            if (wanted.Count == 0)
            {
                return [];
            }

            var slugs = wanted.Select(t => t.Slug).ToList();

            var existing = await _context.BlogTags.Where(t => slugs.Contains(t.Slug)).ToListAsync(cancellationToken);

            var result = new List<BlogTag>(existing);

            foreach (var item in wanted.Where(w => existing.All(e => e.Slug != w.Slug)))
            {
                var tag = new BlogTag { Name = item.Name, Slug = item.Slug };

                _context.BlogTags.Add(tag);

                result.Add(tag);
            }

            return result;
        }

        private async Task SaveAsync(CancellationToken cancellationToken)
        {
            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new ConflictException("این مطلب هم‌زمان توسط عملیات دیگری تغییر کرده است. لطفاً دوباره تلاش کنید.");
            }
            catch (DbUpdateException exception) when (exception.GetBaseException() is SqlException { Number: 2601 or 2627 })
            {
                throw new ConflictException("این نشانی یا تگ هم‌زمان توسط عملیات دیگری ثبت شد. لطفاً دوباره تلاش کنید.");
            }
            catch (DbUpdateException exception) when (exception.GetBaseException() is SqlException { Number: 547 })
            {
                throw new ConflictException(MediaDeletedMessage);
            }
        }

        private static string? Clean(string? value)
        {
            var text = value?.Trim();

            return string.IsNullOrEmpty(text) ? null : text;
        }

        private static Prepared Prepare(SaveBlogPostDto dto)
        {
            var title = dto.Title?.Trim() ?? string.Empty;

            if (title.Length == 0)
            {
                throw new ArgumentException("عنوان مطلب الزامی است.");
            }

            var content = HtmlContentSanitizer.Clean(dto.Content);

            if (!HtmlContentSanitizer.HasVisibleContent(content))
            {
                throw new ArgumentException("متن مطلب الزامی است.");
            }

            var coverAlt = Clean(dto.CoverAlt);

            if (dto.CoverMediaId.HasValue && coverAlt == null)
            {
                throw new ArgumentException("متن جایگزین (alt) تصویر شاخص الزامی است.");
            }

            return new Prepared(
                title,
                Clean(dto.Summary),
                content,
                ExtractImages(content),
                ExtractProducts(content),
                HtmlContentSanitizer.ToPlainText(content),
                dto.CoverMediaId.HasValue ? coverAlt : null,
                Clean(dto.MetaTitle),
                Clean(dto.MetaDescription),
                NormalizeTags(dto.TagNames));
        }

        public async Task<BlogPostDto> CreateAsync(int actorId, SaveBlogPostDto dto, CancellationToken cancellationToken = default)
        {
            var prepared = Prepare(dto);

            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            var mediaIds = prepared.Images.ToList();

            if (dto.CoverMediaId.HasValue)
            {
                mediaIds.Add(dto.CoverMediaId.Value);
            }

            await EnsureMediaAsync(mediaIds, cancellationToken);

            await EnsureReferencesAsync(dto.CategoryId, prepared.ProductIds, cancellationToken);

            var slug = await SlugHelper.GenerateUniqueAsync(
                dto.Slug,
                prepared.Title,
                candidate => SlugTakenAsync(candidate, 0, cancellationToken),
                SlugMaxLength);

            var tags = await ResolveTagsAsync(prepared.Tags, cancellationToken);

            var post = new BlogPost
            {
                Title = prepared.Title,
                Slug = slug,
                Summary = prepared.Summary,
                Content = prepared.Content,
                PlainText = prepared.PlainText,
                MetaTitle = prepared.MetaTitle,
                MetaDescription = prepared.MetaDescription,
                Status = BlogPostStatus.Draft,
                CoverMediaId = dto.CoverMediaId,
                CoverAlt = prepared.CoverAlt,
                CategoryId = dto.CategoryId,
                AuthorUserId = actorId,
                CreatedAt = DateTime.UtcNow,
                Images = prepared.Images.Select(id => new BlogPostImage { MediaId = id }).ToList(),
                ProductLinks = prepared.ProductIds.Select(id => new BlogPostProduct { ProductId = id }).ToList(),
                Tags = tags.Select(t => new BlogPostTag { Tag = t }).ToList()
            };

            _context.BlogPosts.Add(post);

            await SaveAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return await GetDtoAsync(post.Id, cancellationToken);
        }

        public async Task<BlogPostDto> EditAsync(int actorId, int id, EditBlogPostDto dto, CancellationToken cancellationToken = default)
        {
            var prepared = Prepare(dto);

            List<Guid> removed;

            await using (var transaction = await _context.Database.BeginTransactionAsync(cancellationToken))
            {
                var post = await LoadForUpdateAsync(id, cancellationToken);

                await EnsureCanModifyAsync(post, actorId, cancellationToken);

                if (post.DeletedAt != null)
                {
                    throw new ConflictException(TrashedMessage);
                }

                RowVersionGuard.EnsureCurrent(post.RowVersion, dto.RowVersion);

                if (post.Status == BlogPostStatus.Published && !await HasPermissionAsync(actorId, Permissions.Blog.Publish, cancellationToken))
                {
                    throw new ForbiddenException("ویرایش مطلب منتشرشده فقط برای کاربری با مجوز انتشار ممکن است. از مسئول انتشار بخواهید ابتدا انتشار آن را لغو کند.");
                }

                if (post.Status == BlogPostStatus.Published && dto.CoverMediaId == null)
                {
                    throw new ArgumentException("مطلب منتشرشده باید تصویر شاخص داشته باشد.");
                }

                var oldAll = post.Images.Select(i => i.MediaId).ToHashSet();

                if (post.CoverMediaId.HasValue)
                {
                    oldAll.Add(post.CoverMediaId.Value);
                }

                var newAll = prepared.Images.ToHashSet();

                if (dto.CoverMediaId.HasValue)
                {
                    newAll.Add(dto.CoverMediaId.Value);
                }

                await EnsureMediaAsync(newAll.Where(m => !oldAll.Contains(m)), cancellationToken);

                await EnsureReferencesAsync(dto.CategoryId, prepared.ProductIds, cancellationToken);

                var tags = await ResolveTagsAsync(prepared.Tags, cancellationToken);

                post.Title = prepared.Title;
                post.Summary = prepared.Summary;
                post.Content = prepared.Content;
                post.PlainText = prepared.PlainText;
                post.MetaTitle = prepared.MetaTitle ?? post.MetaTitle;
                post.MetaDescription = prepared.MetaDescription ?? post.MetaDescription;
                post.CoverMediaId = dto.CoverMediaId;
                post.CoverAlt = prepared.CoverAlt;
                post.CategoryId = dto.CategoryId;

                if (!string.IsNullOrWhiteSpace(dto.Slug))
                {
                    var slug = await SlugHelper.GenerateUniqueAsync(
                        dto.Slug,
                        prepared.Title,
                        candidate => SlugTakenAsync(candidate, id, cancellationToken),
                        SlugMaxLength);

                    if (slug != post.Slug)
                    {
                        await _context.BlogPostSlugs
                            .Where(s => s.BlogPostId == id && s.Slug == slug)
                            .ExecuteDeleteAsync(cancellationToken);

                        _context.BlogPostSlugs.Add(new BlogPostSlug { BlogPostId = id, Slug = post.Slug });

                        post.Slug = slug;
                    }
                }

                foreach (var image in post.Images.Where(i => !prepared.Images.Contains(i.MediaId)).ToList())
                {
                    post.Images.Remove(image);
                }

                var existingImages = post.Images.Select(i => i.MediaId).ToHashSet();

                foreach (var imageId in prepared.Images.Where(m => !existingImages.Contains(m)))
                {
                    post.Images.Add(new BlogPostImage { MediaId = imageId });
                }

                foreach (var link in post.ProductLinks.Where(l => !prepared.ProductIds.Contains(l.ProductId)).ToList())
                {
                    post.ProductLinks.Remove(link);
                }

                var existingProducts = post.ProductLinks.Select(l => l.ProductId).ToHashSet();

                foreach (var productId in prepared.ProductIds.Where(p => !existingProducts.Contains(p)))
                {
                    post.ProductLinks.Add(new BlogPostProduct { ProductId = productId });
                }

                var keepTagIds = tags.Where(t => t.Id != 0).Select(t => t.Id).ToHashSet();

                foreach (var link in post.Tags.Where(l => !keepTagIds.Contains(l.TagId)).ToList())
                {
                    post.Tags.Remove(link);
                }

                var existingTags = post.Tags.Select(l => l.TagId).ToHashSet();

                foreach (var tag in tags.Where(t => t.Id == 0 || !existingTags.Contains(t.Id)))
                {
                    post.Tags.Add(new BlogPostTag { Tag = tag });
                }

                post.UpdatedAt = DateTime.UtcNow;

                await SaveAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                removed = oldAll.Where(m => !newAll.Contains(m)).ToList();
            }

            if (removed.Count > 0)
            {
                await _mediaService.DeleteIfUnusedAsync(removed);
            }

            return await GetDtoAsync(id, cancellationToken);
        }

        public async Task<BlogPostDto> PublishAsync(int actorId, int id, DateTimeOffset? publishAt, CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;

            DateTime? scheduled = publishAt?.UtcDateTime;

            if (scheduled.HasValue)
            {
                if (scheduled.Value <= now.AddMinutes(1))
                {
                    throw new ArgumentException("زمان انتشار زمان‌بندی‌شده باید حداقل یک دقیقه‌ی بعد باشد.");
                }

                if (scheduled.Value > now.AddDays(365))
                {
                    throw new ArgumentException("زمان انتشار نمی‌تواند بیش از یک سال بعد باشد.");
                }
            }

            await using (var transaction = await _context.Database.BeginTransactionAsync(cancellationToken))
            {
                var post = await LoadForUpdateAsync(id, cancellationToken);

                await EnsureCanModifyAsync(post, actorId, cancellationToken);

                if (post.DeletedAt != null)
                {
                    throw new ConflictException(TrashedMessage);
                }

                var alreadyLive = post.Status == BlogPostStatus.Published && post.PublishedAt <= now;

                if (alreadyLive)
                {
                    throw new ConflictException("این مطلب قبلاً منتشر شده است.");
                }

                if (post.CoverMediaId == null)
                {
                    throw new ArgumentException("برای انتشار مطلب، تصویر شاخص الزامی است.");
                }

                post.PublishedAt = scheduled ?? (post.PublishedAt == null || post.PublishedAt > now ? now : post.PublishedAt);

                post.Status = BlogPostStatus.Published;
                post.UpdatedAt = now;

                await SaveAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);
            }

            return await GetDtoAsync(id, cancellationToken);
        }

        public async Task<BlogPostDto> UnpublishAsync(int actorId, int id, CancellationToken cancellationToken = default)
        {
            await using (var transaction = await _context.Database.BeginTransactionAsync(cancellationToken))
            {
                var post = await LoadForUpdateAsync(id, cancellationToken);

                await EnsureCanModifyAsync(post, actorId, cancellationToken);

                if (post.DeletedAt != null)
                {
                    throw new ConflictException(TrashedMessage);
                }

                if (post.Status == BlogPostStatus.Draft)
                {
                    throw new ConflictException("این مطلب منتشر نشده است.");
                }

                post.Status = BlogPostStatus.Draft;
                post.UpdatedAt = DateTime.UtcNow;

                await SaveAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);
            }

            return await GetDtoAsync(id, cancellationToken);
        }

        public async Task DeleteAsync(int actorId, int id, CancellationToken cancellationToken = default)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            var post = await LoadForUpdateAsync(id, cancellationToken);

            await EnsureCanModifyAsync(post, actorId, cancellationToken);

            if (post.DeletedAt != null)
            {
                throw new ConflictException("این مطلب قبلاً به سطل زباله منتقل شده است.");
            }

            var now = DateTime.UtcNow;

            post.DeletedAt = now;
            post.Status = BlogPostStatus.Draft;
            post.UpdatedAt = now;

            await SaveAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);
        }

        public async Task<BlogPostDto> RestoreAsync(int actorId, int id, CancellationToken cancellationToken = default)
        {
            await using (var transaction = await _context.Database.BeginTransactionAsync(cancellationToken))
            {
                var post = await LoadForUpdateAsync(id, cancellationToken);

                await EnsureCanModifyAsync(post, actorId, cancellationToken);

                if (post.DeletedAt == null)
                {
                    throw new ConflictException("این مطلب در سطل زباله نیست.");
                }

                post.DeletedAt = null;
                post.UpdatedAt = DateTime.UtcNow;

                await SaveAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);
            }

            return await GetDtoAsync(id, cancellationToken);
        }

        public async Task PermanentDeleteAsync(int actorId, int id, CancellationToken cancellationToken = default)
        {
            List<Guid> mediaIds;

            await using (var transaction = await _context.Database.BeginTransactionAsync(cancellationToken))
            {
                var post = await LoadForUpdateAsync(id, cancellationToken);

                await EnsureCanModifyAsync(post, actorId, cancellationToken);

                if (post.DeletedAt == null)
                {
                    throw new ConflictException("ابتدا مطلب را به سطل زباله منتقل کنید.");
                }

                mediaIds = post.Images.Select(i => i.MediaId).ToList();

                if (post.CoverMediaId.HasValue)
                {
                    mediaIds.Add(post.CoverMediaId.Value);
                }

                _context.BlogPosts.Remove(post);

                await SaveAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);
            }

            if (mediaIds.Count > 0)
            {
                await _mediaService.DeleteIfUnusedAsync(mediaIds);
            }
        }

        public async Task<PagedResult<BlogPostListDto>> GetPagedAsync(int actorId, int page, int pageSize, string? search, BlogPostStatus? status, int? categoryId, bool mine, bool trash, CancellationToken cancellationToken = default)
        {
            var skip = ShopHelpers.ToSkip(page, pageSize);

            var onlyOwn = mine || !await CanViewAllAsync(actorId, cancellationToken);

            var now = DateTime.UtcNow;

            var query = _context.BlogPosts.AsNoTracking();

            query = trash
                ? query.Where(p => p.DeletedAt != null)
                : query.Where(p => p.DeletedAt == null);

            var term = search?.Trim();

            if (!string.IsNullOrEmpty(term))
            {
                query = query.Where(p => p.Title.Contains(term) || p.Slug.Contains(term) || (p.Summary != null && p.Summary.Contains(term)));
            }

            if (status.HasValue)
            {
                query = query.Where(p => p.Status == status.Value);
            }

            if (categoryId.HasValue)
            {
                query = query.Where(p => p.CategoryId == categoryId.Value);
            }

            if (onlyOwn)
            {
                query = query.Where(p => p.AuthorUserId == actorId);
            }

            var totalCount = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderByDescending(p => p.CreatedAt)
                .ThenByDescending(p => p.Id)
                .Skip(skip)
                .Take(pageSize)
                .Select(p => new BlogPostListDto
                {
                    Id = p.Id,
                    Title = p.Title,
                    Slug = p.Slug,
                    Summary = p.Summary,
                    Status = p.Status,
                    IsScheduled = p.Status == BlogPostStatus.Published && p.PublishedAt > now,
                    CoverMediaId = p.CoverMediaId,
                    CategoryId = p.CategoryId,
                    CategoryName = p.Category != null ? p.Category.Name : null,
                    AuthorUserId = p.AuthorUserId,
                    AuthorName = _context.Users.Where(u => u.Id == p.AuthorUserId).Select(u => u.FullName).FirstOrDefault(),
                    ViewCount = p.ViewCount,
                    PublishedAt = p.PublishedAt,
                    DeletedAt = p.DeletedAt,
                    CreatedAt = p.CreatedAt,
                    UpdatedAt = p.UpdatedAt
                })
                .ToListAsync(cancellationToken);

            return new PagedResult<BlogPostListDto>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        public async Task<BlogPostDto> GetByIdAsync(int actorId, int id, CancellationToken cancellationToken = default)
        {
            var result = await GetDtoAsync(id, cancellationToken);

            if (result.AuthorUserId != actorId && !await CanViewAllAsync(actorId, cancellationToken))
            {
                throw new ForbiddenException(OwnOnlyMessage);
            }

            return result;
        }

        private async Task<BlogPostDto> GetDtoAsync(int id, CancellationToken cancellationToken)
        {
            var now = DateTime.UtcNow;

            var result = await _context.BlogPosts
                .AsNoTracking()
                .Where(p => p.Id == id)
                .Select(p => new BlogPostDto
                {
                    Id = p.Id,
                    Title = p.Title,
                    Slug = p.Slug,
                    Summary = p.Summary,
                    Content = p.Content,
                    Status = p.Status,
                    IsScheduled = p.Status == BlogPostStatus.Published && p.PublishedAt > now,
                    CoverMediaId = p.CoverMediaId,
                    CoverAlt = p.CoverAlt,
                    MetaTitle = p.MetaTitle,
                    MetaDescription = p.MetaDescription,
                    CategoryId = p.CategoryId,
                    CategoryName = p.Category != null ? p.Category.Name : null,
                    AuthorUserId = p.AuthorUserId,
                    AuthorName = _context.Users.Where(u => u.Id == p.AuthorUserId).Select(u => u.FullName).FirstOrDefault(),
                    ViewCount = p.ViewCount,
                    PublishedAt = p.PublishedAt,
                    DeletedAt = p.DeletedAt,
                    CreatedAt = p.CreatedAt,
                    UpdatedAt = p.UpdatedAt,
                    RowVersion = p.RowVersion,
                    TagNames = p.Tags.Select(t => t.Tag.Name).ToList(),
                    ProductIds = p.ProductLinks.Select(l => l.ProductId).ToList(),
                    ImageMediaIds = p.Images.Select(i => i.MediaId).ToList()
                })
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundException(NotFoundMessage);

            return result;
        }

        private IQueryable<BlogPost> VisibleQuery(DateTime now)
        {
            return _context.BlogPosts
                .AsNoTracking()
                .Where(p => p.DeletedAt == null && p.Status == BlogPostStatus.Published && p.PublishedAt <= now);
        }

        private Expression<Func<BlogPost, PublicBlogPostListDto>> PublicListProjection()
        {
            return p => new PublicBlogPostListDto
            {
                Title = p.Title,
                Slug = p.Slug,
                Summary = p.Summary,
                CoverMediaId = p.CoverMediaId,
                CoverAlt = p.CoverAlt,
                CategoryName = p.Category != null ? p.Category.Name : null,
                CategorySlug = p.Category != null ? p.Category.Slug : null,
                Tags = p.Tags.Select(t => new PublicBlogTagDto { Name = t.Tag.Name, Slug = t.Tag.Slug }).ToList(),
                AuthorName = _context.Users.Where(u => u.Id == p.AuthorUserId).Select(u => u.FullName).FirstOrDefault(),
                ViewCount = p.ViewCount,
                PublishedAt = p.PublishedAt!.Value
            };
        }

        public async Task<PagedResult<PublicBlogPostListDto>> GetPublishedPagedAsync(int page, int pageSize, string? search, string? categorySlug, string? tagSlug, string? sort, CancellationToken cancellationToken = default)
        {
            var skip = ShopHelpers.ToSkip(page, pageSize);

            var query = VisibleQuery(DateTime.UtcNow);

            var term = search?.Trim();

            if (!string.IsNullOrEmpty(term))
            {
                query = query.Where(p => p.Title.Contains(term) || (p.Summary != null && p.Summary.Contains(term)) || p.PlainText.Contains(term));
            }

            var category = categorySlug?.Trim();

            if (!string.IsNullOrEmpty(category))
            {
                query = query.Where(p => p.Category != null && p.Category.Slug == category);
            }

            var tag = tagSlug?.Trim();

            if (!string.IsNullOrEmpty(tag))
            {
                query = query.Where(p => p.Tags.Any(t => t.Tag.Slug == tag));
            }

            var totalCount = await query.CountAsync(cancellationToken);

            var ordered = string.Equals(sort, "popular", StringComparison.OrdinalIgnoreCase)
                ? query.OrderByDescending(p => p.ViewCount).ThenByDescending(p => p.PublishedAt).ThenByDescending(p => p.Id)
                : query.OrderByDescending(p => p.PublishedAt).ThenByDescending(p => p.Id);

            var items = await ordered
                .Skip(skip)
                .Take(pageSize)
                .Select(PublicListProjection())
                .ToListAsync(cancellationToken);

            return new PagedResult<PublicBlogPostListDto>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        private async Task<int> ResolvePostIdAsync(string slug, CancellationToken cancellationToken)
        {
            var id = await _context.BlogPosts
                .AsNoTracking()
                .Where(p => p.Slug == slug)
                .Select(p => (int?)p.Id)
                .FirstOrDefaultAsync(cancellationToken)
                ?? await _context.BlogPostSlugs
                    .AsNoTracking()
                    .Where(s => s.Slug == slug)
                    .Select(s => (int?)s.BlogPostId)
                    .FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundException(NotFoundMessage);

            return id;
        }

        public async Task<PublicBlogPostDto> GetPublishedBySlugAsync(string slug, CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;

            var postId = await ResolvePostIdAsync(slug, cancellationToken);

            var result = await VisibleQuery(now)
                .Where(p => p.Id == postId)
                .Select(p => new PublicBlogPostDto
                {
                    Title = p.Title,
                    Slug = p.Slug,
                    Summary = p.Summary,
                    Content = p.Content,
                    MetaTitle = p.MetaTitle ?? p.Title,
                    MetaDescription = p.MetaDescription ?? p.Summary ?? p.PlainText.Substring(0, 160),
                    CanonicalUrl = p.CanonicalUrl,
                    NoIndex = p.NoIndex,
                    CoverMediaId = p.CoverMediaId,
                    CoverAlt = p.CoverAlt,
                    CategoryName = p.Category != null ? p.Category.Name : null,
                    CategorySlug = p.Category != null ? p.Category.Slug : null,
                    Tags = p.Tags.Select(t => new PublicBlogTagDto { Name = t.Tag.Name, Slug = t.Tag.Slug }).ToList(),
                    AuthorName = _context.Users.Where(u => u.Id == p.AuthorUserId).Select(u => u.FullName).FirstOrDefault(),
                    ViewCount = p.ViewCount,
                    PublishedAt = p.PublishedAt!.Value,
                    ImageMediaIds = p.Images.Select(i => i.MediaId).ToList()
                })
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundException(NotFoundMessage);

            var published = result.PublishedAt;

            result.Previous = await VisibleQuery(now)
                .Where(p => p.PublishedAt < published || (p.PublishedAt == published && p.Id < postId))
                .OrderByDescending(p => p.PublishedAt)
                .ThenByDescending(p => p.Id)
                .Select(p => new PublicBlogLinkDto { Title = p.Title, Slug = p.Slug, CoverMediaId = p.CoverMediaId, CoverAlt = p.CoverAlt })
                .FirstOrDefaultAsync(cancellationToken);

            result.Next = await VisibleQuery(now)
                .Where(p => p.PublishedAt > published || (p.PublishedAt == published && p.Id > postId))
                .OrderBy(p => p.PublishedAt)
                .ThenBy(p => p.Id)
                .Select(p => new PublicBlogLinkDto { Title = p.Title, Slug = p.Slug, CoverMediaId = p.CoverMediaId, CoverAlt = p.CoverAlt })
                .FirstOrDefaultAsync(cancellationToken);

            var relation = await _context.BlogPosts
                .AsNoTracking()
                .Where(p => p.Id == postId)
                .Select(p => new { p.CategoryId, TagIds = p.Tags.Select(t => t.TagId).ToList() })
                .FirstAsync(cancellationToken);

            var categoryId = relation.CategoryId;

            var tagIds = relation.TagIds;

            if (categoryId.HasValue || tagIds.Count > 0)
            {
                result.Related = await VisibleQuery(now)
                    .Where(p => p.Id != postId
                        && ((categoryId != null && p.CategoryId == categoryId) || p.Tags.Any(t => tagIds.Contains(t.TagId))))
                    .OrderByDescending(p => p.Tags.Count(t => tagIds.Contains(t.TagId)))
                    .ThenByDescending(p => p.PublishedAt)
                    .Take(RelatedCount)
                    .Select(PublicListProjection())
                    .ToListAsync(cancellationToken);
            }

            var productIds = HtmlContentSanitizer.ExtractProductIds(result.Content);

            if (productIds.Count > 0)
            {
                var cards = await _context.Products
                    .AsNoTracking()
                    .Where(p => productIds.Contains(p.Id) && p.IsActive && p.Variants.Any(v => v.IsActive))
                    .Select(p => new BlogProductCardDto
                    {
                        Id = p.Id,
                        Name = p.Name,
                        Slug = p.Slug,
                        MinPrice = p.Variants.Where(v => v.IsActive).Min(v => v.Price),
                        InStock = p.Type == Shop_API.Models.ProductModels.ProductType.Downloadable || p.Variants.Any(v => v.IsActive && v.StockQuantity > 0),
                        ImageMediaId = p.Images.OrderByDescending(i => i.IsMain).ThenBy(i => i.DisplayOrder).Select(i => (Guid?)i.MediaId).FirstOrDefault(),
                        ImageAlt = p.Images.OrderByDescending(i => i.IsMain).ThenBy(i => i.DisplayOrder).Select(i => i.AltText).FirstOrDefault()
                    })
                    .ToListAsync(cancellationToken);

                result.Products = productIds
                    .Select(id => cards.FirstOrDefault(c => c.Id == id))
                    .Where(c => c != null)
                    .Select(c => c!)
                    .ToList();
            }

            result.CommentCount = await _context.BlogComments
                .CountAsync(c => c.BlogPostId == postId && c.Status == BlogCommentStatus.Approved, cancellationToken);

            result.Content = HtmlContentSanitizer.ResolveMedia(result.Content);

            return result;
        }

        public async Task RegisterViewAsync(string slug, string viewerKey, CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;

            var postId = await ResolvePostIdAsync(slug, cancellationToken);

            var visible = await VisibleQuery(now).AnyAsync(p => p.Id == postId, cancellationToken);

            if (!visible)
            {
                throw new NotFoundException(NotFoundMessage);
            }

            var key = $"blog-view:{viewerKey}:{postId}";

            if (_cache.TryGetValue(key, out _))
            {
                return;
            }

            _cache.Set(key, true, ViewWindow);

            await _context.BlogPosts
                .Where(p => p.Id == postId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(p => p.ViewCount, p => p.ViewCount + 1), cancellationToken);

            await _pageViews.CountAsync(PageType.Blog, postId, cancellationToken);
        }
    }
}
