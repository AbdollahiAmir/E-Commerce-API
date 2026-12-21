using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.DTOs.ProductDTOs;
using Shop_API.Data;
using Shop_API.Exceptions;
using Shop_API.Logics.Helpers.CategoryHelpers;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.ProductHelpers;
using Shop_API.Logics.Helpers.VariantHelpers;
using Shop_API.Logics.IServices.IAuthServices;
using Shop_API.Logics.IServices.IMediaServices;
using Shop_API.Logics.IServices.IProductServices;
using Shop_API.Logics.IServices.IVariantServices;
using Shop_API.Logics.Services.VariantServices;
using Shop_API.Models.AttributeModels;
using Shop_API.Models.BrandModels;
using Shop_API.Models.CategoryModels;
using Shop_API.Models.DownloadModels;
using Shop_API.Models.OrderModels;
using Shop_API.Models.ProductModels;
using Shop_API.Models.VariantModels;

namespace Shop_API.Logics.Services.ProductServices
{
    public class ProductService : IProductService
    {
        private const int MaxPageSize = 100;
        private const int SlugMaxLength = 250;
        private const int MaxCategoriesPerProduct = 10;
        private const string ReferenceDeletedMessage = "برند یا دسته‌بندی انتخاب‌شده هم‌زمان حذف شد. لطفاً دوباره تلاش کنید.";
        private const string DeleteBlockedMessage = "این محصول به داده‌ی دیگری وابسته است و قابل حذف نیست.";

        private readonly AppDbContext _context;
        private readonly IMediaService _mediaService;
        private readonly ICurrentUser _currentUser;
        private readonly IVariantService _variantService;

        public ProductService(AppDbContext context, IMediaService mediaService, ICurrentUser currentUser, IVariantService variantService)
        {
            _variantService = variantService;
            _context = context;
            _mediaService = mediaService;
            _currentUser = currentUser;
        }

        private async Task<CategoryTree> LoadTreeAsync(CancellationToken cancellationToken)
        {
            var rows = await _context.Categories.AsNoTracking().Select(c => new { c.Id, c.ParentCategoryId }).ToListAsync(cancellationToken);

            return new CategoryTree(rows.Select(r => (r.Id, r.ParentCategoryId)));
        }

        private async Task<List<Category>> LoadCategoriesAsync(List<int> ids, CancellationToken cancellationToken)
        {
            if (ids.Count == 0)
            {
                throw new ArgumentException("حداقل یک دسته‌بندی باید انتخاب شود.");
            }

            if (ids.Count > MaxCategoriesPerProduct)
            {
                throw new ArgumentException($"هر محصول حداکثر می‌تواند در {MaxCategoriesPerProduct} دسته‌بندی باشد.");
            }

            var categories = await _context.Categories.Where(c => ids.Contains(c.Id)).ToListAsync(cancellationToken);

            if (categories.Count != ids.Count)
            {
                throw new ArgumentException("یک یا چند دسته‌بندی انتخاب‌شده یافت نشد.");
            }

            return categories;
        }

        private async Task EnsureBrandAssignableAsync(int brandId, CancellationToken cancellationToken)
        {
            var isActive = await _context.Brands
                .Where(b => b.Id == brandId)
                .Select(b => (bool?)b.IsActive)
                .FirstOrDefaultAsync(cancellationToken);

            if (isActive == null)
            {
                throw new ArgumentException("برند انتخاب‌شده یافت نشد.");
            }

            if (!isActive.Value)
            {
                throw new ArgumentException("برند انتخاب‌شده غیرفعال است.");
            }
        }

        private static void EnsureCategoriesActive(IEnumerable<Category> categories)
        {
            var inactive = categories.FirstOrDefault(c => !c.IsActive);

            if (inactive != null)
            {
                throw new ArgumentException($"دسته‌بندی «{inactive.Name}» غیرفعال است.");
            }
        }

        private static string? NormalizeDescription(string? description)
        {
            var value = description?.Trim();

            return string.IsNullOrEmpty(value) ? null : value;
        }

        private async Task LockVariantsAsync(int productId, CancellationToken cancellationToken)
        {
            await _context.Database
                .SqlQuery<int>($"SELECT [Id] AS [Value] FROM [ProductVariants] WITH (UPDLOCK, ROWLOCK) WHERE [ProductId] = {productId}")
                .ToListAsync(cancellationToken);
        }

        private async Task SaveAsync(string foreignKeyConflictMessage, CancellationToken cancellationToken)
        {
            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new ConflictException("این محصول هم‌زمان توسط عملیات دیگری تغییر کرده است. لطفاً دوباره تلاش کنید.");
            }
            catch (DbUpdateException exception) when (exception.GetBaseException() is SqlException { Number: 2601 or 2627 } sqlException)
            {
                if (sqlException.Message.Contains("IX_ProductVariants_SKU", StringComparison.OrdinalIgnoreCase))
                {
                    throw new ConflictException("این SKU قبلاً ثبت شده است.");
                }

                throw new ConflictException("این نشانی (Slug) هم‌زمان توسط محصول دیگری ثبت شد. لطفاً دوباره تلاش کنید.");
            }
            catch (DbUpdateException exception) when (exception.GetBaseException() is SqlException { Number: 547 })
            {
                throw new ConflictException(foreignKeyConflictMessage);
            }
        }

        private async Task<ProductDto> GetRequiredDtoAsync(int id, CancellationToken cancellationToken)
        {
            return await GetByIdAsync(id, cancellationToken) ?? throw new NotFoundException("محصول مورد نظر یافت نشد.");
        }

        private async Task<ProductVariant> BuildDefaultVariantAsync(CreateProductDto dto, CancellationToken cancellationToken)
        {
            var sku = string.IsNullOrWhiteSpace(dto.Sku) ? await _variantService.GenerateUniqueSkuAsync(null, cancellationToken) : VariantService.NormalizeSku(dto.Sku);

            var price = VariantService.ValidatePrice(dto.Price ?? throw new ArgumentException("قیمت الزامی است."));

            if (await _context.ProductVariants.AnyAsync(v => v.SKU == sku, cancellationToken))
            {
                throw new ConflictException("این SKU قبلاً ثبت شده است.");
            }

            return new ProductVariant
            {
                SKU = sku,
                Price = price,
                CostPrice = dto.CostPrice.HasValue ? VariantService.ValidatePrice(dto.CostPrice.Value) : null,
                StockQuantity = dto.Type == ProductType.Downloadable ? 0 : VariantService.ValidateStock(dto.StockQuantity),
                UseProductDescription = true,
                UseProductImages = true,
                IsActive = true,
                CombinationKey = VariantCombinationKey.Build([]),
                CreatedAt = DateTime.UtcNow
            };
        }

        public async Task<ProductDto> CreateAsync(CreateProductDto dto, CancellationToken cancellationToken = default)
        {
            var name = dto.Name?.Trim() ?? string.Empty;

            if (name.Length == 0)
            {
                throw new ArgumentException("نام محصول الزامی است.");
            }

            if (!Enum.IsDefined(dto.Type))
            {
                throw new ArgumentException("نوع محصول معتبر نیست.");
            }

            if (dto.IsActive)
            {
                if (dto.Type == ProductType.Variable)
                {
                    throw new ArgumentException("محصول متغیر هنوز تنوعی ندارد. ابتدا آن را غیرفعال بسازید و پس از افزودن تنوع، فعالش کنید.");
                }

                await _currentUser.EnsureCanActivateAsync(cancellationToken);
            }

            var variantItems = dto.Variants ?? [];

            if (variantItems.Count > 0 && dto.Type != ProductType.Variable)
            {
                throw new ArgumentException("فقط محصول متغیر می‌تواند تنوع داشته باشد.");
            }

            var defaultVariant = dto.Type == ProductType.Variable ? null : await BuildDefaultVariantAsync(dto, cancellationToken);

            var extraVariants = await _variantService.BuildVariantsAsync(variantItems, cancellationToken);

            var categories = await LoadCategoriesAsync((dto.CategoryIds ?? []).Distinct().ToList(), cancellationToken);

            EnsureCategoriesActive(categories);

            if (dto.BrandId.HasValue)
            {
                if (dto.Type == ProductType.Downloadable)
                {
                    throw new ArgumentException("محصول دانلودی برند ندارد.");
                }

                await EnsureBrandAssignableAsync(dto.BrandId.Value, cancellationToken);
            }

            var slug = await SlugHelper.GenerateUniqueAsync(dto.Slug, name, candidate => _context.Products.AnyAsync(p => p.Slug == candidate, cancellationToken), SlugMaxLength);

            var product = new Product
            {
                Name = name,
                Slug = slug,
                Description = NormalizeDescription(dto.Description),
                BrandId = dto.BrandId,
                IsActive = dto.IsActive,
                Type = dto.Type,
                DownloadLimit = dto.Type == ProductType.Downloadable && dto.DownloadLimit > 0 ? dto.DownloadLimit : null,
                DownloadExpiryDays = dto.Type == ProductType.Downloadable && dto.DownloadExpiryDays > 0 ? dto.DownloadExpiryDays : null,
                CreatedAt = DateTime.UtcNow
            };

            if (defaultVariant != null)
            {
                product.Variants.Add(defaultVariant);
            }

            foreach (var variant in extraVariants)
            {
                product.Variants.Add(variant);
            }

            foreach (var category in categories)
            {
                product.Categories.Add(category);
            }

            _context.Products.Add(product);

            await SaveAsync(ReferenceDeletedMessage, cancellationToken);

            return await GetRequiredDtoAsync(product.Id, cancellationToken);
        }

        public async Task<PagedResult<ProductListDto>> GetPagedAsync(int page, int pageSize, string? search, int? brandId, int? categoryId, bool? isActive, ProductType? type, CancellationToken cancellationToken = default)
        {
            if (page < 1)
            {
                throw new ArgumentException("شماره صفحه باید بزرگ‌تر یا مساوی ۱ باشد.");
            }

            if (pageSize < 1 || pageSize > MaxPageSize)
            {
                throw new ArgumentException($"تعداد آیتم‌های هر صفحه باید بین ۱ تا {MaxPageSize} باشد.");
            }

            var skip = (long)(page - 1) * pageSize;

            if (skip > int.MaxValue)
            {
                throw new ArgumentException("شماره صفحه معتبر نیست.");
            }

            var query = _context.Products.AsNoTracking();

            var term = search?.Trim();

            if (!string.IsNullOrEmpty(term))
            {
                query = query.Where(p => p.Name.Contains(term) || p.Slug.Contains(term));
            }

            if (brandId.HasValue)
            {
                query = query.Where(p => p.BrandId == brandId.Value);
            }

            if (isActive.HasValue)
            {
                query = query.Where(p => p.IsActive == isActive.Value);
            }

            if (type.HasValue)
            {
                if (!Enum.IsDefined(type.Value))
                {
                    throw new ArgumentException("نوع محصول معتبر نیست.");
                }

                query = query.Where(p => p.Type == type.Value);
            }

            if (categoryId.HasValue)
            {
                var tree = await LoadTreeAsync(cancellationToken);

                if (!tree.Contains(categoryId.Value))
                {
                    throw new ArgumentException("دسته‌بندی انتخاب‌شده برای فیلتر یافت نشد.");
                }

                var categoryIds = tree.GetDescendantIds(categoryId.Value);

                categoryIds.Add(categoryId.Value);

                query = query.Where(p => p.Categories.Any(c => categoryIds.Contains(c.Id)));
            }

            var totalCount = await query.CountAsync(cancellationToken);

            var items = await query.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id).Skip((int)skip).Take(pageSize).Select(p => new ProductListDto
            {
                Id = p.Id,
                Name = p.Name,
                Slug = p.Slug,
                BrandId = p.BrandId,
                BrandName = p.Brand != null ? p.Brand.Name : null,
                IsActive = p.IsActive,
                VariantCount = p.Variants.Count(),
                Type = p.Type,
                CreatedAt = p.CreatedAt
            }).ToListAsync(cancellationToken);

            return new PagedResult<ProductListDto>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        public Task<ProductDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            return _context.Products.AsNoTracking().Where(p => p.Id == id).Select(p => new ProductDto
            {
                Id = p.Id,
                RowVersion = p.RowVersion,
                Name = p.Name,
                Slug = p.Slug,
                Description = p.Description,
                BrandId = p.BrandId,
                BrandName = p.Brand != null ? p.Brand.Name : null,
                Categories = p.Categories.OrderBy(c => c.Name).Select(c => new ProductCategoryDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    Slug = c.Slug
                }).ToList(),
                IsActive = p.IsActive,
                VariantCount = p.Variants.Count(),
                Type = p.Type,
                DefaultVariantId = p.Type == ProductType.Variable ? null : p.Variants.Select(v => (int?)v.Id).FirstOrDefault(),
                DownloadLimit = p.DownloadLimit,
                DownloadExpiryDays = p.DownloadExpiryDays,
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt
            }).FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<ProductDto> EditAsync(int id, EditProductDto dto, CancellationToken cancellationToken = default)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            await _context.LockProductAsync(id, cancellationToken);

            var product = await _context.Products.Include(p => p.Categories).FirstOrDefaultAsync(p => p.Id == id, cancellationToken) ?? throw new NotFoundException("محصول مورد نظر یافت نشد.");

            RowVersionGuard.EnsureCurrent(product.RowVersion, dto.RowVersion);

            if (dto.BrandId.HasValue && dto.RemoveBrand)
            {
                throw new ArgumentException("نمی‌توان هم‌زمان برند جدید تعیین کرد و برند فعلی را حذف کرد.");
            }

            var changed = false;

            if (dto.Name != null)
            {
                var name = dto.Name.Trim();

                if (name.Length == 0)
                {
                    throw new ArgumentException("نام محصول نمی‌تواند خالی باشد.");
                }

                if (name != product.Name)
                {
                    product.Name = name;

                    changed = true;
                }
            }

            if (dto.Slug != null)
            {
                var slug = await SlugHelper.GenerateUniqueAsync(dto.Slug, product.Name, candidate => _context.Products.AnyAsync(p => p.Slug == candidate && p.Id != product.Id, cancellationToken), SlugMaxLength);

                if (slug != product.Slug)
                {
                    product.Slug = slug;

                    changed = true;
                }
            }

            if (dto.Description != null)
            {
                var description = NormalizeDescription(dto.Description);

                if (description != product.Description)
                {
                    product.Description = description;

                    changed = true;
                }
            }

            if (dto.RemoveBrand && product.BrandId != null)
            {
                product.BrandId = null;

                changed = true;
            }

            if (dto.BrandId.HasValue && dto.BrandId != product.BrandId)
            {
                if (product.Type == ProductType.Downloadable)
                {
                    throw new ArgumentException("محصول دانلودی برند ندارد.");
                }

                await EnsureBrandAssignableAsync(dto.BrandId.Value, cancellationToken);

                product.BrandId = dto.BrandId;

                changed = true;
            }

            if (dto.CategoryIds != null)
            {
                var ids = dto.CategoryIds.Distinct().ToList();

                var categories = await LoadCategoriesAsync(ids, cancellationToken);

                var currentIds = product.Categories.Select(c => c.Id).ToHashSet();

                if (!currentIds.SetEquals(ids))
                {
                    EnsureCategoriesActive(categories.Where(c => !currentIds.Contains(c.Id)));

                    foreach (var removed in product.Categories.Where(c => !ids.Contains(c.Id)).ToList())
                    {
                        product.Categories.Remove(removed);
                    }

                    foreach (var added in categories.Where(c => !currentIds.Contains(c.Id)))
                    {
                        product.Categories.Add(added);
                    }

                    changed = true;
                }
            }

            if (dto.DownloadLimit.HasValue || dto.DownloadExpiryDays.HasValue)
            {
                if (product.Type != ProductType.Downloadable)
                {
                    throw new ArgumentException("محدودیت دانلود فقط برای محصول دانلودی است.");
                }

                var limit = dto.DownloadLimit.HasValue ? (dto.DownloadLimit > 0 ? dto.DownloadLimit : null) : product.DownloadLimit;

                var expiry = dto.DownloadExpiryDays.HasValue ? (dto.DownloadExpiryDays > 0 ? dto.DownloadExpiryDays : null) : product.DownloadExpiryDays;

                if (limit != product.DownloadLimit || expiry != product.DownloadExpiryDays)
                {
                    product.DownloadLimit = limit;
                    product.DownloadExpiryDays = expiry;

                    changed = true;
                }
            }

            if (dto.IsActive.HasValue && dto.IsActive.Value != product.IsActive)
            {
                await _currentUser.EnsureCanActivateAsync(cancellationToken);

                if (dto.IsActive.Value && !await _context.ProductVariants.AnyAsync(v => v.ProductId == id && v.IsActive, cancellationToken))
                {
                    throw new ConflictException("محصول بدون نوع فعال قابل فعال‌سازی نیست.");
                }

                product.IsActive = dto.IsActive.Value;

                changed = true;
            }

            if (changed)
            {
                product.UpdatedAt = DateTime.UtcNow;

                await SaveAsync(ReferenceDeletedMessage, cancellationToken);

                await transaction.CommitAsync(cancellationToken);
            }

            return await GetRequiredDtoAsync(product.Id, cancellationToken);
        }

        public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            await _context.LockProductAsync(id, cancellationToken);

            await LockVariantsAsync(id, cancellationToken);

            var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == id, cancellationToken) ?? throw new NotFoundException("محصول مورد نظر یافت نشد.");

            var mediaIds = await _context.ProductVariantImages
                .AsNoTracking()
                .Where(i => i.ProductVariant.ProductId == id)
                .Select(i => i.MediaId)
                .Distinct()
                .ToListAsync(cancellationToken);

            mediaIds.AddRange(await _context.ProductImages
                .AsNoTracking()
                .Where(i => i.ProductId == id)
                .Select(i => i.MediaId)
                .ToListAsync(cancellationToken));

            if (product.Type == ProductType.Downloadable)
            {
                var sold = await _context.OrderItems.AnyAsync(i => i.ProductId == id && i.IsDownloadable
                    && i.Order.Status != OrderStatus.Cancelled && i.Order.Status != OrderStatus.Expired, cancellationToken);

                if (sold)
                {
                    throw new ConflictException("این محصول دانلودی فروخته شده و خریداران به فایل آن دسترسی دارند. به‌جای حذف، غیرفعالش کنید.");
                }

                await _context.DownloadRecords
                    .Where(r => r.ProductFile.ProductId == id)
                    .ExecuteDeleteAsync(cancellationToken);
            }

            _context.Products.Remove(product);

            await SaveAsync(DeleteBlockedMessage, cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            if (mediaIds.Count > 0)
            {
                await _mediaService.DeleteIfUnusedAsync(mediaIds);
            }
        }
    }
}