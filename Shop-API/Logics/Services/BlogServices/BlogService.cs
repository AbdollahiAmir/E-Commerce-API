using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Shop_API.Constants;
using Shop_API.Data;
using Shop_API.DTOs.BlogDTOs;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.Exceptions;
using Shop_API.Logics.Helpers;
using Shop_API.Logics.IServices.IAuthServices;
using Shop_API.Logics.IServices.IBlogServices;
using Shop_API.Logics.IServices.IMediaServices;
using Shop_API.Models.BlogModels;

namespace Shop_API.Logics.Services.BlogServices
{
    public class BlogService : IBlogService
    {
        private const int SlugMaxLength = 200;
        private const int MaxBodyImages = 50;
        private const string NotFoundMessage = "مطلب مورد نظر یافت نشد.";
        private const string MediaDeletedMessage = "تصویر انتخاب‌شده هم‌زمان حذف شد. لطفاً دوباره تلاش کنید.";
        private const string TrashedMessage = "این مطلب در سطل زباله است. ابتدا آن را بازیابی کنید.";
        private const string OwnOnlyMessage = "شما فقط به مطالب خودتان دسترسی دارید.";

        private readonly AppDbContext _context;
        private readonly IMediaService _mediaService;
        private readonly IUserAccessService _access;

        public BlogService(AppDbContext context, IMediaService mediaService, IUserAccessService access)
        {
            _context = context;
            _mediaService = mediaService;
            _access = access;
        }

        private static List<Guid> ExtractImages(string content)
        {
            var ids = HtmlContentSanitizer.ExtractMediaIds(content);

            if (ids.Count > MaxBodyImages)
            {
                throw new ArgumentException($"تعداد تصاویر داخل متن نباید بیشتر از {MaxBodyImages} باشد.");
            }

            return ids;
        }

        private async Task<bool> HasPermissionAsync(int actorId, string permission, CancellationToken cancellationToken)
        {
            var access = await _access.GetAsync(actorId, cancellationToken);

            return access is { IsActive: true } && access.Permissions.Contains(permission);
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
                .FirstAsync(p => p.Id == id, cancellationToken);
        }

        private async Task EnsureMediaAsync(IEnumerable<Guid> mediaIds, CancellationToken cancellationToken)
        {
            foreach (var mediaId in mediaIds.Distinct().OrderBy(m => m))
            {
                await MediaLockHelper.EnsureAvailableAsync(_context, mediaId, cancellationToken);
            }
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
                throw new ConflictException("این نشانی (Slug) هم‌زمان توسط مطلب دیگری ثبت شد. لطفاً دوباره تلاش کنید.");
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

        private static (string Title, string? Summary, string Content, List<Guid> Images, string PlainText, string? CoverAlt) Prepare(SaveBlogPostDto dto)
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

            return (title, Clean(dto.Summary), content, ExtractImages(content), HtmlContentSanitizer.ToPlainText(content), dto.CoverMediaId.HasValue ? coverAlt : null);
        }

        public async Task<BlogPostDto> CreateAsync(int actorId, SaveBlogPostDto dto, CancellationToken cancellationToken = default)
        {
            var (title, summary, content, images, plainText, coverAlt) = Prepare(dto);

            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            var mediaIds = images.ToList();

            if (dto.CoverMediaId.HasValue)
            {
                mediaIds.Add(dto.CoverMediaId.Value);
            }

            await EnsureMediaAsync(mediaIds, cancellationToken);

            var slug = await SlugHelper.GenerateUniqueAsync(
                dto.Slug,
                title,
                candidate => SlugTakenAsync(candidate, 0, cancellationToken),
                SlugMaxLength);

            var post = new BlogPost
            {
                Title = title,
                Slug = slug,
                Summary = summary,
                Content = content,
                PlainText = plainText,
                Status = BlogPostStatus.Draft,
                CoverMediaId = dto.CoverMediaId,
                CoverAlt = coverAlt,
                AuthorUserId = actorId,
                CreatedAt = DateTime.UtcNow,
                Images = images.Select(id => new BlogPostImage { MediaId = id }).ToList()
            };

            _context.BlogPosts.Add(post);

            await SaveAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return await GetDtoAsync(post.Id, cancellationToken);
        }

        public async Task<BlogPostDto> EditAsync(int actorId, int id, EditBlogPostDto dto, CancellationToken cancellationToken = default)
        {
            var (title, summary, content, images, plainText, coverAlt) = Prepare(dto);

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

                var newAll = images.ToHashSet();

                if (dto.CoverMediaId.HasValue)
                {
                    newAll.Add(dto.CoverMediaId.Value);
                }

                await EnsureMediaAsync(newAll.Where(m => !oldAll.Contains(m)), cancellationToken);

                post.Title = title;
                post.Summary = summary;
                post.Content = content;
                post.PlainText = plainText;
                post.CoverMediaId = dto.CoverMediaId;
                post.CoverAlt = coverAlt;

                if (!string.IsNullOrWhiteSpace(dto.Slug))
                {
                    var slug = await SlugHelper.GenerateUniqueAsync(
                        dto.Slug,
                        title,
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

                foreach (var image in post.Images.Where(i => !images.Contains(i.MediaId)).ToList())
                {
                    post.Images.Remove(image);
                }

                var existing = post.Images.Select(i => i.MediaId).ToHashSet();

                foreach (var imageId in images.Where(m => !existing.Contains(m)))
                {
                    post.Images.Add(new BlogPostImage { MediaId = imageId });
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

        private async Task<BlogPostDto> ChangeStatusAsync(int actorId, int id, BlogPostStatus target, CancellationToken cancellationToken)
        {
            await using (var transaction = await _context.Database.BeginTransactionAsync(cancellationToken))
            {
                var post = await LoadForUpdateAsync(id, cancellationToken);

                await EnsureCanModifyAsync(post, actorId, cancellationToken);

                if (post.DeletedAt != null)
                {
                    throw new ConflictException(TrashedMessage);
                }

                if (post.Status == target)
                {
                    throw new ConflictException(target == BlogPostStatus.Published
                        ? "این مطلب قبلاً منتشر شده است."
                        : "این مطلب منتشر نشده است.");
                }

                if (target == BlogPostStatus.Published)
                {
                    if (post.CoverMediaId == null)
                    {
                        throw new ArgumentException("برای انتشار مطلب، تصویر شاخص الزامی است.");
                    }

                    post.PublishedAt ??= DateTime.UtcNow;
                }

                post.Status = target;
                post.UpdatedAt = DateTime.UtcNow;

                await SaveAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);
            }

            return await GetDtoAsync(id, cancellationToken);
        }

        public Task<BlogPostDto> PublishAsync(int actorId, int id, CancellationToken cancellationToken = default)
            => ChangeStatusAsync(actorId, id, BlogPostStatus.Published, cancellationToken);

        public Task<BlogPostDto> UnpublishAsync(int actorId, int id, CancellationToken cancellationToken = default)
            => ChangeStatusAsync(actorId, id, BlogPostStatus.Draft, cancellationToken);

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

        public async Task<PagedResult<BlogPostListDto>> GetPagedAsync(int actorId, int page, int pageSize, string? search, BlogPostStatus? status, bool mine, bool trash, CancellationToken cancellationToken = default)
        {
            var skip = ShopHelpers.ToSkip(page, pageSize);

            var onlyOwn = mine || !await HasPermissionAsync(actorId, Permissions.Blog.ManageAll, cancellationToken);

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
                    CoverMediaId = p.CoverMediaId,
                    AuthorUserId = p.AuthorUserId,
                    AuthorName = _context.Users.Where(u => u.Id == p.AuthorUserId).Select(u => u.FullName).FirstOrDefault(),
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

            if (result.AuthorUserId != actorId && !await HasPermissionAsync(actorId, Permissions.Blog.ManageAll, cancellationToken))
            {
                throw new ForbiddenException(OwnOnlyMessage);
            }

            return result;
        }

        private async Task<BlogPostDto> GetDtoAsync(int id, CancellationToken cancellationToken)
        {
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
                    CoverMediaId = p.CoverMediaId,
                    CoverAlt = p.CoverAlt,
                    AuthorUserId = p.AuthorUserId,
                    AuthorName = _context.Users.Where(u => u.Id == p.AuthorUserId).Select(u => u.FullName).FirstOrDefault(),
                    PublishedAt = p.PublishedAt,
                    DeletedAt = p.DeletedAt,
                    CreatedAt = p.CreatedAt,
                    UpdatedAt = p.UpdatedAt,
                    RowVersion = p.RowVersion,
                    ImageMediaIds = p.Images.Select(i => i.MediaId).ToList()
                })
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundException(NotFoundMessage);

            return result;
        }

        public async Task<PagedResult<PublicBlogPostListDto>> GetPublishedPagedAsync(int page, int pageSize, string? search, CancellationToken cancellationToken = default)
        {
            var skip = ShopHelpers.ToSkip(page, pageSize);

            var now = DateTime.UtcNow;

            var query = _context.BlogPosts
                .AsNoTracking()
                .Where(p => p.DeletedAt == null && p.Status == BlogPostStatus.Published && p.PublishedAt <= now);

            var term = search?.Trim();

            if (!string.IsNullOrEmpty(term))
            {
                query = query.Where(p => p.Title.Contains(term) || (p.Summary != null && p.Summary.Contains(term)) || p.PlainText.Contains(term));
            }

            var totalCount = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderByDescending(p => p.PublishedAt)
                .ThenByDescending(p => p.Id)
                .Skip(skip)
                .Take(pageSize)
                .Select(p => new PublicBlogPostListDto
                {
                    Title = p.Title,
                    Slug = p.Slug,
                    Summary = p.Summary,
                    CoverMediaId = p.CoverMediaId,
                    CoverAlt = p.CoverAlt,
                    AuthorName = _context.Users.Where(u => u.Id == p.AuthorUserId).Select(u => u.FullName).FirstOrDefault(),
                    PublishedAt = p.PublishedAt!.Value
                })
                .ToListAsync(cancellationToken);

            return new PagedResult<PublicBlogPostListDto>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        public async Task<PublicBlogPostDto> GetPublishedBySlugAsync(string slug, CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;

            var postId = await _context.BlogPosts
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

            var result = await _context.BlogPosts
                .AsNoTracking()
                .Where(p => p.Id == postId && p.DeletedAt == null && p.Status == BlogPostStatus.Published && p.PublishedAt <= now)
                .Select(p => new PublicBlogPostDto
                {
                    Title = p.Title,
                    Slug = p.Slug,
                    Summary = p.Summary,
                    Content = p.Content,
                    CoverMediaId = p.CoverMediaId,
                    CoverAlt = p.CoverAlt,
                    AuthorName = _context.Users.Where(u => u.Id == p.AuthorUserId).Select(u => u.FullName).FirstOrDefault(),
                    PublishedAt = p.PublishedAt!.Value,
                    ImageMediaIds = p.Images.Select(i => i.MediaId).ToList()
                })
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundException(NotFoundMessage);

            result.Content = HtmlContentSanitizer.ResolveMedia(result.Content);

            return result;
        }
    }
}
