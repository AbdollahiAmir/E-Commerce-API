using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Shop_API.Data;
using Shop_API.DTOs.CategoryDTOs;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.Exceptions;
using Shop_API.Logics.Helpers.CategoryHelpers;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.MediaHelpers;
using Shop_API.Logics.IServices.ICategoryServices;
using Shop_API.Logics.IServices.IMediaServices;
using Shop_API.Models.CategoryModels;

namespace Shop_API.Logics.Services.CategoryServices
{
    public class CategoryService : ICategoryService
    {
        private const int MaxPageSize = 100;
        private const int SlugMaxLength = 200;
        private const int MaxDepth = 5;
        private const string ReferenceDeletedMessage = "تصویر یا دسته‌بندی والد انتخاب‌شده هم‌زمان حذف شد. لطفاً دوباره تلاش کنید.";
        private const string DeleteConflictMessage = "هم‌زمان محصول یا زیردسته‌ای به این دسته‌بندی اضافه شد. لطفاً دوباره تلاش کنید.";
        private const string HasProductsMessage = "این دسته‌بندی دارای محصول است و قابل حذف نیست. در صورت نیاز می‌توانید آن را غیرفعال کنید.";

        private readonly AppDbContext _context;
        private readonly IMediaService _mediaService;

        public CategoryService(AppDbContext context, IMediaService mediaService)
        {
            _context = context;
            _mediaService = mediaService;
        }

        private static string? NormalizeDescription(string? description)
        {
            var value = description?.Trim();
            return string.IsNullOrEmpty(value) ? null : value;
        }

        private static CategoryDto Map(Category category, IReadOnlyList<CategoryBreadcrumbDto> breadcrumb)
        {
            return new CategoryDto
            {
                Id = category.Id,
                RowVersion = category.RowVersion,
                Name = category.Name,
                Slug = category.Slug,
                Description = category.Description,
                ImageMediaId = category.ImageMediaId,
                ImageAlt = category.ImageAlt,
                ParentCategoryId = category.ParentCategoryId,
                Breadcrumb = breadcrumb,
                IsActive = category.IsActive,
                CreatedAt = category.CreatedAt,
                UpdatedAt = category.UpdatedAt
            };
        }

        private async Task<CategoryTree> LoadTreeAsync(CancellationToken cancellationToken)
        {
            var rows = await _context.Categories
                .AsNoTracking()
                .Select(c => new { c.Id, c.ParentCategoryId })
                .ToListAsync(cancellationToken);

            return new CategoryTree(rows.Select(r => (r.Id, r.ParentCategoryId)));
        }

        private async Task<IReadOnlyList<CategoryBreadcrumbDto>> GetBreadcrumbAsync(int id, CancellationToken cancellationToken)
        {
            var tree = await LoadTreeAsync(cancellationToken);
            var ancestorIds = tree.GetAncestorIds(id);

            if (ancestorIds.Count == 0)
                return [];

            var items = await _context.Categories
                .AsNoTracking()
                .Where(c => ancestorIds.Contains(c.Id))
                .Select(c => new CategoryBreadcrumbDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    Slug = c.Slug
                })
                .ToListAsync(cancellationToken);

            var byId = items.ToDictionary(i => i.Id);

            return ancestorIds
                .Where(byId.ContainsKey)
                .Select(a => byId[a])
                .ToList();
        }

        private async Task EnsureParentValidAsync(int? categoryId, int parentId, CancellationToken cancellationToken)
        {
            var tree = await LoadTreeAsync(cancellationToken);

            if (!tree.Contains(parentId))
                throw new ArgumentException("دسته‌بندی والد انتخاب‌شده یافت نشد.");

            var height = 1;

            if (categoryId.HasValue)
            {
                if (parentId == categoryId.Value)
                    throw new ArgumentException("یک دسته‌بندی نمی‌تواند والد خودش باشد.");

                if (tree.GetDescendantIds(categoryId.Value).Contains(parentId))
                    throw new ArgumentException("دسته‌بندی والد نمی‌تواند یکی از زیرمجموعه‌های همین دسته‌بندی باشد.");

                height = tree.GetHeight(categoryId.Value);
            }

            if (tree.GetDepth(parentId) + height > MaxDepth)
                throw new ArgumentException($"عمق درخت دسته‌بندی نمی‌تواند بیشتر از {MaxDepth} سطح باشد.");
        }

        private async Task<IDbContextTransaction> BeginTreeChangeAsync(CancellationToken cancellationToken)
        {
            var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                await _context.Database.ExecuteSqlRawAsync(
                    "DECLARE @result int; " +
                    "EXEC @result = sp_getapplock @Resource = N'category-tree', @LockMode = N'Exclusive', @LockOwner = N'Transaction', @LockTimeout = 10000; " +
                    "IF @result < 0 THROW 50001, N'category-tree lock failed', 1;",
                    cancellationToken);
            }
            catch (SqlException exception) when (exception.Number == 50001)
            {
                await transaction.DisposeAsync();
                throw new ConflictException("درخت دسته‌بندی در حال تغییر است. لطفاً دوباره تلاش کنید.");
            }

            return transaction;
        }

        private async Task SaveAsync(string foreignKeyConflictMessage, CancellationToken cancellationToken)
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
                throw new ConflictException("این نشانی (Slug) هم‌زمان توسط دسته‌بندی دیگری ثبت شد. لطفاً دوباره تلاش کنید.");
            }
            catch (DbUpdateException exception) when (exception.GetBaseException() is SqlException { Number: 547 })
            {
                throw new ConflictException(foreignKeyConflictMessage);
            }
        }

        public async Task<CategoryDto> CreateAsync(CreateCategoryDto dto, CancellationToken cancellationToken = default)
        {
            var name = dto.Name?.Trim() ?? string.Empty;

            if (name.Length == 0)
                throw new ArgumentException("نام دسته‌بندی الزامی است.");

            await using var transaction = dto.ParentCategoryId.HasValue
                ? await BeginTreeChangeAsync(cancellationToken)
                : await _context.Database.BeginTransactionAsync(cancellationToken);

            if (dto.ImageMediaId.HasValue)
            {
                await MediaLockHelper.EnsureAvailableAsync(
                    _context,
                    dto.ImageMediaId.Value,
                    cancellationToken);
            }

            if (dto.ParentCategoryId.HasValue)
                await EnsureParentValidAsync(null, dto.ParentCategoryId.Value, cancellationToken);

            var slug = await SlugHelper.GenerateUniqueAsync(
                dto.Slug,
                name,
                candidate => _context.Categories.AnyAsync(c => c.Slug == candidate, cancellationToken),
                SlugMaxLength);

            var category = new Category
            {
                Name = name,
                Slug = slug,
                Description = NormalizeDescription(dto.Description),
                ImageMediaId = dto.ImageMediaId,
                ImageAlt = dto.ImageMediaId.HasValue && !string.IsNullOrWhiteSpace(dto.ImageAlt) ? dto.ImageAlt.Trim() : null,
                ParentCategoryId = dto.ParentCategoryId,
                IsActive = dto.IsActive,
                CreatedAt = DateTime.UtcNow
            };

            _context.Categories.Add(category);

            await SaveAsync(ReferenceDeletedMessage, cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return Map(category, await GetBreadcrumbAsync(category.Id, cancellationToken));
        }

        public async Task<PagedResult<CategoryListDto>> GetPagedAsync(int page, int pageSize, string? search, CancellationToken cancellationToken = default)
        {
            if (page < 1)
                throw new ArgumentException("شماره صفحه باید بزرگ‌تر یا مساوی ۱ باشد.");

            if (pageSize < 1 || pageSize > MaxPageSize)
                throw new ArgumentException($"تعداد آیتم‌های هر صفحه باید بین ۱ تا {MaxPageSize} باشد.");

            var skip = (long)(page - 1) * pageSize;

            if (skip > int.MaxValue)
                throw new ArgumentException("شماره صفحه معتبر نیست.");

            var query = _context.Categories.AsNoTracking();
            var term = search?.Trim();

            if (!string.IsNullOrEmpty(term))
                query = query.Where(c => c.Name.Contains(term) || c.Slug.Contains(term));

            var totalCount = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderBy(c => c.Name)
                .ThenBy(c => c.Id)
                .Skip((int)skip)
                .Take(pageSize)
                .Select(c => new CategoryListDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    Slug = c.Slug,
                    ParentCategoryId = c.ParentCategoryId,
                    ImageMediaId = c.ImageMediaId,
                    IsActive = c.IsActive,
                    ChildCount = c.ChildCategories.Count(),
                    DirectProductCount = c.Products.Count()
                })
                .ToListAsync(cancellationToken);

            var tree = await LoadTreeAsync(cancellationToken);
            foreach (var item in items)
            {
                var ids = tree.GetDescendantIds(item.Id);
                ids.Add(item.Id);

                item.TotalProductCount = await _context.Products.CountAsync(p => p.Categories.Any(c => ids.Contains(c.Id)), cancellationToken);
            }

            return new PagedResult<CategoryListDto>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        public async Task<IReadOnlyList<CategoryTreeDto>> GetTreeAsync(CancellationToken cancellationToken = default)
        {
            var rows = await _context.Categories
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .ThenBy(c => c.Id)
                .Select(c => new
                {
                    c.ParentCategoryId,
                    Node = new CategoryTreeDto
                    {
                        Id = c.Id,
                        Name = c.Name,
                        Slug = c.Slug,
                        ImageMediaId = c.ImageMediaId,
                        IsActive = c.IsActive
                    }
                })
                .ToListAsync(cancellationToken);

            var nodes = rows.ToDictionary(r => r.Node.Id, r => r.Node);
            var roots = new List<CategoryTreeDto>();

            foreach (var row in rows)
            {
                if (row.ParentCategoryId.HasValue &&
                    nodes.TryGetValue(row.ParentCategoryId.Value, out var parent))
                {
                    parent.Children.Add(row.Node);
                }
                else
                {
                    roots.Add(row.Node);
                }
            }

            return roots;
        }

        public async Task<CategoryDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var category = await _context.Categories
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

            if (category == null)
                return null;

            return Map(category, await GetBreadcrumbAsync(id, cancellationToken));
        }

        public async Task<CategoryDto> EditAsync(int id, EditCategoryDto dto, CancellationToken cancellationToken = default)
        {
            var treeChanged = dto.ParentCategoryId.HasValue || dto.RemoveParent;

            await using var transaction = treeChanged
                ? await BeginTreeChangeAsync(cancellationToken)
                : await _context.Database.BeginTransactionAsync(cancellationToken);

            var category = await _context.Categories
                .FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
                ?? throw new NotFoundException("دسته‌بندی مورد نظر یافت نشد.");

            RowVersionGuard.EnsureCurrent(category.RowVersion, dto.RowVersion);

            if (dto.ImageMediaId.HasValue && dto.RemoveImage)
                throw new ArgumentException("نمی‌توان هم‌زمان تصویر جدید تعیین کرد و تصویر فعلی را حذف کرد.");

            if (dto.ParentCategoryId.HasValue && dto.RemoveParent)
                throw new ArgumentException("نمی‌توان هم‌زمان والد جدید تعیین کرد و دسته‌بندی را به دسته‌ی اصلی تبدیل کرد.");

            var previousImageMediaId = category.ImageMediaId;
            var changed = false;

            if (dto.Name != null)
            {
                var name = dto.Name.Trim();

                if (name.Length == 0)
                    throw new ArgumentException("نام دسته‌بندی نمی‌تواند خالی باشد.");

                if (name != category.Name)
                {
                    category.Name = name;
                    changed = true;
                }
            }

            if (dto.Slug != null)
            {
                var slug = await SlugHelper.GenerateUniqueAsync(
                    dto.Slug,
                    category.Name,
                    candidate => _context.Categories.AnyAsync(c => c.Slug == candidate && c.Id != category.Id, cancellationToken),
                    SlugMaxLength);

                if (slug != category.Slug)
                {
                    category.Slug = slug;
                    changed = true;
                }
            }

            if (dto.Description != null)
            {
                var description = NormalizeDescription(dto.Description);

                if (description != category.Description)
                {
                    category.Description = description;
                    changed = true;
                }
            }

            if (dto.RemoveImage && category.ImageMediaId != null)
            {
                category.ImageMediaId = null;
                category.ImageAlt = null;
                changed = true;
            }

            if (dto.ImageMediaId.HasValue && dto.ImageMediaId != category.ImageMediaId)
            {
                await MediaLockHelper.EnsureAvailableAsync(
                    _context,
                    dto.ImageMediaId.Value,
                    cancellationToken);

                category.ImageMediaId = dto.ImageMediaId;
                changed = true;
            }

            if (dto.ImageAlt != null && category.ImageMediaId.HasValue)
            {
                var imageAlt = string.IsNullOrWhiteSpace(dto.ImageAlt) ? null : dto.ImageAlt.Trim();

                if (imageAlt != category.ImageAlt)
                {
                    category.ImageAlt = imageAlt;
                    changed = true;
                }
            }

            if (dto.RemoveParent && category.ParentCategoryId != null)
            {
                category.ParentCategoryId = null;
                changed = true;
            }

            if (dto.ParentCategoryId.HasValue && dto.ParentCategoryId != category.ParentCategoryId)
            {
                await EnsureParentValidAsync(category.Id, dto.ParentCategoryId.Value, cancellationToken);
                category.ParentCategoryId = dto.ParentCategoryId;
                changed = true;
            }

            if (dto.IsActive.HasValue && dto.IsActive.Value != category.IsActive)
            {
                category.IsActive = dto.IsActive.Value;
                changed = true;
            }

            if (changed)
            {
                category.UpdatedAt = DateTime.UtcNow;

                await SaveAsync(ReferenceDeletedMessage, cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);

            if (changed &&
                previousImageMediaId.HasValue &&
                previousImageMediaId != category.ImageMediaId)
            {
                await _mediaService.DeleteIfUnusedAsync([previousImageMediaId.Value]);
            }

            return Map(category, await GetBreadcrumbAsync(category.Id, cancellationToken));
        }

        public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            await using var transaction =
                await BeginTreeChangeAsync(cancellationToken);

            var category = await _context.Categories
                .FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
                ?? throw new NotFoundException("دسته‌بندی مورد نظر یافت نشد.");

            var hasProducts = await _context.Categories
                .AnyAsync(c => c.Id == id && c.Products.Any(), cancellationToken);

            if (hasProducts)
                throw new ConflictException(HasProductsMessage);

            var imageMediaId = category.ImageMediaId;
            var now = DateTime.UtcNow;

            await _context.Categories
                .Where(c => c.ParentCategoryId == id)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(c => c.ParentCategoryId, category.ParentCategoryId)
                        .SetProperty(c => c.UpdatedAt, (DateTime?)now),
                    cancellationToken);

            _context.Categories.Remove(category);

            await SaveAsync(DeleteConflictMessage, cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            if (imageMediaId.HasValue)
                await _mediaService.DeleteIfUnusedAsync([imageMediaId.Value]);
        }
    }
}