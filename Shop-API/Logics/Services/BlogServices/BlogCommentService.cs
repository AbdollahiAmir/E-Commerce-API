using Microsoft.EntityFrameworkCore;
using Shop_API.Constants;
using Shop_API.DTOs.BlogDTOs;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.Data;
using Shop_API.Exceptions;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.ProductHelpers;
using Shop_API.Logics.IServices.IAuthServices;
using Shop_API.Logics.IServices.IBlogServices;
using Shop_API.Logics.IServices.ISettingServices;
using Shop_API.Models.BlogModels;
using System.Text.RegularExpressions;

namespace Shop_API.Logics.Services.BlogServices
{
    public class BlogCommentService : IBlogCommentService
    {
        private const int MaxPendingPerUser = 20;
        private const string PostNotFound = "مطلب مورد نظر یافت نشد.";
        private const string CommentNotFound = "نظر مورد نظر یافت نشد.";

        private readonly AppDbContext _context;
        private readonly ISettingService _settings;
        private readonly IUserAccessService _access;

        public BlogCommentService(AppDbContext context, ISettingService settings, IUserAccessService access)
        {
            _context = context;
            _settings = settings;
            _access = access;
        }

        private async Task<int> ResolvePostIdAsync(string slug, CancellationToken cancellationToken)
        {
            var now = DateTime.UtcNow;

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
                ?? throw new NotFoundException(PostNotFound);

            var visible = await _context.BlogPosts
                .AnyAsync(p => p.Id == id && p.DeletedAt == null && p.Status == BlogPostStatus.Published && p.PublishedAt <= now, cancellationToken);

            if (!visible)
            {
                throw new NotFoundException(PostNotFound);
            }

            return id;
        }

        private static string NormalizeBody(string? body)
        {
            var text = new string((body ?? string.Empty).Where(c => !char.IsControl(c) || c == '\n' || c == '\r').ToArray());

            text = text.Replace("\r\n", "\n").Replace('\r', '\n').Trim();

            text = Regex.Replace(text, @"\n{3,}", "\n\n");

            if (text.Length < 2 || text.Length > 2000)
            {
                throw new ArgumentException("متن نظر باید بین ۲ تا ۲۰۰۰ کاراکتر باشد.");
            }

            return text;
        }

        public async Task<PagedResult<PublicBlogCommentDto>> GetPublicAsync(string slug, int page, int pageSize, CancellationToken cancellationToken = default)
        {
            var skip = ShopHelpers.ToSkip(page, pageSize);

            var postId = await ResolvePostIdAsync(slug, cancellationToken);

            var top = _context.BlogComments
                .AsNoTracking()
                .Where(c => c.BlogPostId == postId && c.ParentId == null && c.Status == BlogCommentStatus.Approved);

            var totalCount = await top.CountAsync(cancellationToken);

            var items = await top
                .OrderBy(c => c.CreatedAt)
                .ThenBy(c => c.Id)
                .Skip(skip)
                .Take(pageSize)
                .Select(c => new PublicBlogCommentDto
                {
                    Id = c.Id,
                    ParentId = c.ParentId,
                    AuthorName = _context.Users.Where(u => u.Id == c.UserId).Select(u => u.FullName).FirstOrDefault() ?? "کاربر حذف‌شده",
                    Body = c.Body,
                    CreatedAt = c.CreatedAt
                })
                .ToListAsync(cancellationToken);

            var ids = items.Select(i => i.Id).ToList();

            if (ids.Count > 0)
            {
                var replies = await _context.BlogComments
                    .AsNoTracking()
                    .Where(c => c.ParentId != null && ids.Contains(c.ParentId.Value) && c.Status == BlogCommentStatus.Approved)
                    .OrderBy(c => c.CreatedAt)
                    .ThenBy(c => c.Id)
                    .Select(c => new PublicBlogCommentDto
                    {
                        Id = c.Id,
                        ParentId = c.ParentId,
                        AuthorName = _context.Users.Where(u => u.Id == c.UserId).Select(u => u.FullName).FirstOrDefault() ?? "کاربر حذف‌شده",
                        Body = c.Body,
                        CreatedAt = c.CreatedAt
                    })
                    .ToListAsync(cancellationToken);

                foreach (var item in items)
                {
                    item.Replies = replies.Where(r => r.ParentId == item.Id).ToList();
                }
            }

            return new PagedResult<PublicBlogCommentDto>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        public async Task<BlogCommentCreatedDto> CreateAsync(int userId, string slug, SaveBlogCommentDto dto, CancellationToken cancellationToken = default)
        {
            var access = await _access.GetAsync(userId, cancellationToken);

            if (access is not { IsActive: true })
            {
                throw new ForbiddenException("حساب کاربری شما فعال نیست.");
            }

            var body = NormalizeBody(dto.Body);

            var postId = await ResolvePostIdAsync(slug, cancellationToken);

            if (dto.ParentId.HasValue)
            {
                var parentId = dto.ParentId.Value;

                var parentValid = await _context.BlogComments
                    .AnyAsync(c => c.Id == parentId && c.BlogPostId == postId && c.ParentId == null && c.Status == BlogCommentStatus.Approved, cancellationToken);

                if (!parentValid)
                {
                    throw new ArgumentException("نظر مورد نظر برای پاسخ معتبر نیست.");
                }
            }

            var moderator = access.Permissions.Contains(Permissions.Blog.Comments);

            if (!moderator)
            {
                var pending = await _context.BlogComments
                    .CountAsync(c => c.UserId == userId && c.Status == BlogCommentStatus.Pending, cancellationToken);

                if (pending >= MaxPendingPerUser)
                {
                    throw new ConflictException("تعداد نظرهای در انتظار تأیید شما به سقف مجاز رسیده است. پس از بررسی، دوباره تلاش کنید.");
                }
            }

            var approved = moderator || await _settings.GetValueAsync(SettingKeys.BlogAutoApproveComments, cancellationToken) == 1;

            var now = DateTime.UtcNow;

            var comment = new BlogComment
            {
                BlogPostId = postId,
                ParentId = dto.ParentId,
                UserId = userId,
                Body = body,
                Status = approved ? BlogCommentStatus.Approved : BlogCommentStatus.Pending,
                CreatedAt = now,
                ModeratedByUserId = moderator ? userId : null,
                ModeratedAt = moderator ? now : null
            };

            _context.BlogComments.Add(comment);

            await _context.SaveChangesAsync(cancellationToken);

            return new BlogCommentCreatedDto { Id = comment.Id, Status = comment.Status };
        }

        private IQueryable<BlogCommentAdminDto> AdminProjection(IQueryable<BlogComment> query)
        {
            return query.Select(c => new BlogCommentAdminDto
            {
                Id = c.Id,
                BlogPostId = c.BlogPostId,
                PostTitle = c.BlogPost.Title,
                PostSlug = c.BlogPost.Slug,
                ParentId = c.ParentId,
                UserId = c.UserId,
                AuthorName = _context.Users.Where(u => u.Id == c.UserId).Select(u => u.FullName).FirstOrDefault(),
                Body = c.Body,
                Status = c.Status,
                CreatedAt = c.CreatedAt,
                ModeratedByUserId = c.ModeratedByUserId,
                ModeratedByName = _context.Users.Where(u => u.Id == c.ModeratedByUserId).Select(u => u.FullName).FirstOrDefault(),
                ModeratedAt = c.ModeratedAt
            });
        }

        public async Task<PagedResult<BlogCommentAdminDto>> GetPagedAsync(int page, int pageSize, BlogCommentStatus? status, int? postId, string? search, CancellationToken cancellationToken = default)
        {
            var skip = ShopHelpers.ToSkip(page, pageSize);

            var query = _context.BlogComments.AsNoTracking();

            if (status.HasValue)
            {
                query = query.Where(c => c.Status == status.Value);
            }

            if (postId.HasValue)
            {
                query = query.Where(c => c.BlogPostId == postId.Value);
            }

            var term = search?.Trim();

            if (!string.IsNullOrEmpty(term))
            {
                query = query.Where(c => c.Body.Contains(term));
            }

            var totalCount = await query.CountAsync(cancellationToken);

            var items = await AdminProjection(query.OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id).Skip(skip).Take(pageSize))
                .ToListAsync(cancellationToken);

            return new PagedResult<BlogCommentAdminDto>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        private async Task<BlogCommentAdminDto> SetStatusAsync(int adminId, int id, BlogCommentStatus status, CancellationToken cancellationToken)
        {
            var comment = await _context.BlogComments.FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
                ?? throw new NotFoundException(CommentNotFound);

            if (comment.Status == status)
            {
                throw new ConflictException(status == BlogCommentStatus.Approved
                    ? "این نظر قبلاً تأیید شده است."
                    : "این نظر قبلاً رد شده است.");
            }

            comment.Status = status;
            comment.ModeratedByUserId = adminId;
            comment.ModeratedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            return await AdminProjection(_context.BlogComments.AsNoTracking().Where(c => c.Id == id)).FirstAsync(cancellationToken);
        }

        public Task<BlogCommentAdminDto> ApproveAsync(int adminId, int id, CancellationToken cancellationToken = default)
            => SetStatusAsync(adminId, id, BlogCommentStatus.Approved, cancellationToken);

        public Task<BlogCommentAdminDto> RejectAsync(int adminId, int id, CancellationToken cancellationToken = default)
            => SetStatusAsync(adminId, id, BlogCommentStatus.Rejected, cancellationToken);

        public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            if (!await _context.BlogComments.AnyAsync(c => c.Id == id, cancellationToken))
            {
                throw new NotFoundException(CommentNotFound);
            }

            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            await _context.BlogComments.Where(c => c.ParentId == id).ExecuteDeleteAsync(cancellationToken);

            await _context.BlogComments.Where(c => c.Id == id).ExecuteDeleteAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);
        }
    }
}
