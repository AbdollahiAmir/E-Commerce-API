using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Shop_API.DTOs.BlogDTOs;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.Data;
using Shop_API.Exceptions;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.ProductHelpers;
using Shop_API.Logics.IServices.IBlogServices;
using Shop_API.Models.BlogModels;

namespace Shop_API.Logics.Services.BlogServices
{
    public class BlogTaxonomyService : IBlogTaxonomyService
    {
        private const int SlugMaxLength = 100;
        private const string CategoryNotFound = "دسته‌بندی مورد نظر یافت نشد.";
        private const string TagNotFound = "تگ مورد نظر یافت نشد.";

        private readonly AppDbContext _context;

        public BlogTaxonomyService(AppDbContext context)
        {
            _context = context;
        }

        private static string? Clean(string? value)
        {
            var text = value?.Trim();

            return string.IsNullOrEmpty(text) ? null : text;
        }

        private async Task SaveAsync(CancellationToken cancellationToken)
        {
            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new ConflictException("این دسته‌بندی هم‌زمان توسط عملیات دیگری تغییر کرده است. لطفاً دوباره تلاش کنید.");
            }
            catch (DbUpdateException exception) when (exception.GetBaseException() is SqlException { Number: 2601 or 2627 })
            {
                throw new ConflictException("این نشانی (Slug) قبلاً ثبت شده است.");
            }
        }

        public async Task<List<BlogCategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken = default)
        {
            return await _context.BlogCategories
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .Select(c => new BlogCategoryDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    Slug = c.Slug,
                    Description = c.Description,
                    PostCount = c.Posts.Count(p => p.DeletedAt == null),
                    CreatedAt = c.CreatedAt,
                    RowVersion = c.RowVersion
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<BlogCategoryDto> GetCategoryAsync(int id, CancellationToken cancellationToken = default)
        {
            return await _context.BlogCategories
                .AsNoTracking()
                .Where(c => c.Id == id)
                .Select(c => new BlogCategoryDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    Slug = c.Slug,
                    Description = c.Description,
                    PostCount = c.Posts.Count(p => p.DeletedAt == null),
                    CreatedAt = c.CreatedAt,
                    RowVersion = c.RowVersion
                })
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundException(CategoryNotFound);
        }

        public async Task<BlogCategoryDto> CreateCategoryAsync(SaveBlogCategoryDto dto, CancellationToken cancellationToken = default)
        {
            var name = Clean(dto.Name) ?? throw new ArgumentException("نام دسته‌بندی الزامی است.");

            var slug = await SlugHelper.GenerateUniqueAsync(
                dto.Slug,
                name,
                candidate => _context.BlogCategories.AnyAsync(c => c.Slug == candidate, cancellationToken),
                SlugMaxLength);

            var category = new BlogCategory
            {
                Name = name,
                Slug = slug,
                Description = Clean(dto.Description)
            };

            _context.BlogCategories.Add(category);

            await SaveAsync(cancellationToken);

            return await GetCategoryAsync(category.Id, cancellationToken);
        }

        public async Task<BlogCategoryDto> EditCategoryAsync(int id, EditBlogCategoryDto dto, CancellationToken cancellationToken = default)
        {
            var category = await _context.BlogCategories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
                ?? throw new NotFoundException(CategoryNotFound);

            RowVersionGuard.EnsureCurrent(category.RowVersion, dto.RowVersion);

            var name = Clean(dto.Name) ?? throw new ArgumentException("نام دسته‌بندی الزامی است.");

            category.Name = name;
            category.Description = Clean(dto.Description);

            if (!string.IsNullOrWhiteSpace(dto.Slug))
            {
                category.Slug = await SlugHelper.GenerateUniqueAsync(
                    dto.Slug,
                    name,
                    candidate => _context.BlogCategories.AnyAsync(c => c.Slug == candidate && c.Id != id, cancellationToken),
                    SlugMaxLength);
            }

            category.UpdatedAt = DateTime.UtcNow;

            await SaveAsync(cancellationToken);

            return await GetCategoryAsync(id, cancellationToken);
        }

        public async Task DeleteCategoryAsync(int id, CancellationToken cancellationToken = default)
        {
            if (!await _context.BlogCategories.AnyAsync(c => c.Id == id, cancellationToken))
            {
                throw new NotFoundException(CategoryNotFound);
            }

            if (await _context.BlogPosts.AnyAsync(p => p.CategoryId == id, cancellationToken))
            {
                throw new ConflictException("این دسته‌بندی به مطلبی اختصاص دارد (حتی در سطل زباله). ابتدا دسته‌ی مطالب را تغییر دهید.");
            }

            await _context.BlogCategories.Where(c => c.Id == id).ExecuteDeleteAsync(cancellationToken);
        }

        public async Task<PagedResult<BlogTagDto>> GetTagsAsync(int page, int pageSize, string? search, CancellationToken cancellationToken = default)
        {
            var skip = ShopHelpers.ToSkip(page, pageSize);

            var query = _context.BlogTags.AsNoTracking();

            var term = search?.Trim();

            if (!string.IsNullOrEmpty(term))
            {
                query = query.Where(t => t.Name.Contains(term) || t.Slug.Contains(term));
            }

            var totalCount = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderBy(t => t.Name)
                .Skip(skip)
                .Take(pageSize)
                .Select(t => new BlogTagDto
                {
                    Id = t.Id,
                    Name = t.Name,
                    Slug = t.Slug,
                    PostCount = t.Posts.Count(l => l.BlogPost.DeletedAt == null)
                })
                .ToListAsync(cancellationToken);

            return new PagedResult<BlogTagDto>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        public async Task DeleteTagAsync(int id, CancellationToken cancellationToken = default)
        {
            var deleted = await _context.BlogTags.Where(t => t.Id == id).ExecuteDeleteAsync(cancellationToken);

            if (deleted == 0)
            {
                throw new NotFoundException(TagNotFound);
            }
        }

        public async Task<List<PublicBlogCategoryDto>> GetPublicCategoriesAsync(CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;

            return await _context.BlogCategories
                .AsNoTracking()
                .Where(c => c.Posts.Any(p => p.DeletedAt == null && p.Status == BlogPostStatus.Published && p.PublishedAt <= now))
                .OrderBy(c => c.Name)
                .Select(c => new PublicBlogCategoryDto
                {
                    Name = c.Name,
                    Slug = c.Slug,
                    Description = c.Description,
                    PostCount = c.Posts.Count(p => p.DeletedAt == null && p.Status == BlogPostStatus.Published && p.PublishedAt <= now)
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<List<PublicBlogTagDto>> GetPublicTagsAsync(int limit, CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;

            var take = Math.Clamp(limit, 1, 100);

            return await _context.BlogTags
                .AsNoTracking()
                .Select(t => new PublicBlogTagDto
                {
                    Name = t.Name,
                    Slug = t.Slug,
                    PostCount = t.Posts.Count(l => l.BlogPost.DeletedAt == null && l.BlogPost.Status == BlogPostStatus.Published && l.BlogPost.PublishedAt <= now)
                })
                .Where(t => t.PostCount > 0)
                .OrderByDescending(t => t.PostCount)
                .ThenBy(t => t.Name)
                .Take(take)
                .ToListAsync(cancellationToken);
        }
    }
}
