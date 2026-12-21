using Microsoft.EntityFrameworkCore;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.DTOs.StoreDTOs;
using Shop_API.Data;
using Shop_API.Exceptions;
using Shop_API.Logics.Helpers.CategoryHelpers;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.ProductHelpers;
using Shop_API.Logics.IServices.IStoreServices;
using Shop_API.Models.AttributeModels;
using Shop_API.Models.BrandModels;
using Shop_API.Models.ProductModels;

namespace Shop_API.Logics.Services.StoreServices
{
    public class StoreService : IStoreService
    {
        private const int MaxQuantity = 100;
        private const int MaxSearchLength = 100;

        private readonly AppDbContext _context;

        public StoreService(AppDbContext context)
        {
            _context = context;
        }

        private IQueryable<Product> VisibleProducts()
            => _context.Products.AsNoTracking().Where(p => p.IsActive && p.Variants.Any(v => v.IsActive) && (p.Type != ProductType.Downloadable || p.Files.Any()));

        private async Task<(CategoryTree Tree, HashSet<int> Visible)> LoadVisibleCategoriesAsync(CancellationToken cancellationToken)
        {
            var rows = await _context.Categories
                .AsNoTracking()
                .Select(c => new { c.Id, c.ParentCategoryId, c.IsActive })
                .ToListAsync(cancellationToken);

            var tree = new CategoryTree(rows.Select(r => (r.Id, r.ParentCategoryId)));

            var active = rows.Where(r => r.IsActive).Select(r => r.Id).ToHashSet();

            var visible = active.Where(id => tree.GetAncestorIds(id).All(active.Contains)).ToHashSet();

            return (tree, visible);
        }

        public async Task<PagedResult<StoreProductListDto>> GetProductsAsync(int page, int pageSize, string? search, string? categorySlug, string? brandSlug, decimal? minPrice, decimal? maxPrice, bool inStockOnly, string? sort, IReadOnlyList<string>? attributes, CancellationToken cancellationToken = default)
        {
            var skip = ShopHelpers.ToSkip(page, pageSize);

            if (minPrice < 0 || maxPrice < 0 || (minPrice > maxPrice))
            {
                throw new ArgumentException("بازه‌ی قیمت معتبر نیست.");
            }

            var query = VisibleProducts();

            var term = search?.Trim();

            if (!string.IsNullOrEmpty(term))
            {
                if (term.Length > MaxSearchLength)
                {
                    throw new ArgumentException("عبارت جست‌وجو بیش از حد طولانی است.");
                }

                var sku = term.ToUpperInvariant();

                query = query.Where(p => p.Name.Contains(term)
                    || (p.Brand != null && p.Brand.IsActive && p.Brand.Name.Contains(term))
                    || p.Variants.Any(v => v.IsActive && v.SKU == sku));
            }

            if (!string.IsNullOrWhiteSpace(brandSlug))
            {
                var slug = brandSlug.Trim();

                query = query.Where(p => p.Brand != null && p.Brand.IsActive && p.Brand.Slug == slug);
            }

            query = await ScopeByCategoryAsync(query, categorySlug, cancellationToken);

            query = ApplyAttributeFilters(query, attributes);

            if (minPrice.HasValue)
            {
                var min = minPrice.Value;

                query = query.Where(p => p.Variants.Any(v => v.IsActive && v.Price >= min));
            }

            if (maxPrice.HasValue)
            {
                var max = maxPrice.Value;

                query = query.Where(p => p.Variants.Any(v => v.IsActive && v.Price <= max));
            }

            if (inStockOnly)
            {
                query = query.Where(p => p.Type == ProductType.Downloadable || p.Variants.Any(v => v.IsActive && v.StockQuantity > 0));
            }

            query = sort switch
            {
                null or "" or "newest" => query.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id),
                "oldest" => query.OrderBy(p => p.CreatedAt).ThenBy(p => p.Id),
                "price_asc" => query.OrderBy(p => p.Variants.Where(v => v.IsActive).Min(v => v.Price)).ThenBy(p => p.Id),
                "price_desc" => query.OrderByDescending(p => p.Variants.Where(v => v.IsActive).Min(v => v.Price)).ThenBy(p => p.Id),
                "name" => query.OrderBy(p => p.Name).ThenBy(p => p.Id),
                _ => throw new ArgumentException("مرتب‌سازی باید newest، oldest، price_asc، price_desc یا name باشد.")
            };

            var totalCount = await query.CountAsync(cancellationToken);

            var items = await ToCardsAsync(query.Skip(skip).Take(pageSize), cancellationToken);

            return new PagedResult<StoreProductListDto>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        private async Task<IQueryable<Product>> ScopeByCategoryAsync(IQueryable<Product> query, string? categorySlug, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(categorySlug))
            {
                return query;
            }

            var slug = categorySlug.Trim();

            var (tree, visible) = await LoadVisibleCategoriesAsync(cancellationToken);

            var root = await _context.Categories
                .AsNoTracking()
                .Where(c => c.Slug == slug)
                .Select(c => (int?)c.Id)
                .FirstOrDefaultAsync(cancellationToken);

            if (root == null || !visible.Contains(root.Value))
            {
                throw new NotFoundException("دسته‌بندی مورد نظر یافت نشد.");
            }

            var ids = tree.GetDescendantIds(root.Value).Where(visible.Contains).ToList();

            ids.Add(root.Value);

            return query.Where(p => p.Categories.Any(c => ids.Contains(c.Id)));
        }

        private IQueryable<Product> ApplyAttributeFilters(IQueryable<Product> query, IReadOnlyList<string>? attributes)
        {
            if (attributes == null || attributes.Count == 0)
            {
                return query;
            }

            if (attributes.Count > 10)
            {
                throw new ArgumentException("حداکثر ۱۰ فیلتر ویژگی مجاز است.");
            }

            var parsed = new List<(string Code, string Value)>();

            foreach (var raw in attributes)
            {
                var index = raw?.IndexOf(':') ?? -1;

                if (index <= 0 || index == raw!.Length - 1)
                {
                    throw new ArgumentException("فیلتر ویژگی باید به شکل code:value باشد.");
                }

                var code = raw[..index].Trim();

                var value = raw[(index + 1)..].Trim();

                if (code.Length == 0 || value.Length == 0 || code.Length > 100 || value.Length > 150)
                {
                    throw new ArgumentException("فیلتر ویژگی معتبر نیست.");
                }

                parsed.Add((code, value));
            }

            var variants = _context.ProductVariants.AsNoTracking().Where(v => v.IsActive);

            foreach (var group in parsed.GroupBy(x => x.Code))
            {
                var code = group.Key;

                var values = group.Select(x => x.Value).Distinct().ToList();

                variants = variants.Where(v => v.AttributeValues.Any(a => a.ProductAttribute.IsActive && a.ProductAttribute.Code == code && values.Contains(a.Value)));
            }

            return query.Where(p => variants.Any(v => v.ProductId == p.Id));
        }

        public async Task<StoreFiltersDto> GetFiltersAsync(string? categorySlug, CancellationToken cancellationToken = default)
        {
            var query = await ScopeByCategoryAsync(VisibleProducts(), categorySlug, cancellationToken);

            var prices = await query
                .SelectMany(p => p.Variants)
                .Where(v => v.IsActive)
                .GroupBy(_ => 1)
                .Select(g => new { Min = g.Min(v => v.Price), Max = g.Max(v => v.Price) })
                .FirstOrDefaultAsync(cancellationToken);

            var brands = await query
                .Where(p => p.Brand != null && p.Brand.IsActive)
                .GroupBy(p => new { p.Brand!.Name, p.Brand.Slug })
                .Select(g => new StoreFilterBrandDto { Name = g.Key.Name, Slug = g.Key.Slug, Count = g.Count() })
                .OrderBy(b => b.Name)
                .ToListAsync(cancellationToken);

            var rows = await query
                .SelectMany(p => p.Variants.Where(v => v.IsActive).SelectMany(v => v.AttributeValues.Where(a => a.ProductAttribute.IsActive).Select(a => new
                {
                    a.ProductAttribute.Code,
                    a.ProductAttribute.Name,
                    a.ProductAttribute.IsColor,
                    a.Value,
                    a.ColorCode,
                    ProductId = p.Id
                })))
                .Distinct()
                .Take(5000)
                .ToListAsync(cancellationToken);

            var attributes = rows
                .GroupBy(r => new { r.Code, r.Name, r.IsColor })
                .Select(g => new StoreFilterAttributeDto
                {
                    Code = g.Key.Code,
                    Name = g.Key.Name,
                    IsColor = g.Key.IsColor,
                    Values = g.GroupBy(r => new { r.Value, r.ColorCode })
                        .Select(v => new StoreFilterValueDto { Value = v.Key.Value, ColorCode = v.Key.ColorCode, Count = v.Select(x => x.ProductId).Distinct().Count() })
                        .OrderBy(v => v.Value)
                        .ToList()
                })
                .OrderBy(a => a.Name)
                .ToList();

            return new StoreFiltersDto
            {
                MinPrice = prices?.Min,
                MaxPrice = prices?.Max,
                Brands = brands,
                Attributes = attributes
            };
        }

        private async Task<List<StoreProductListDto>> ToCardsAsync(IQueryable<Product> query, CancellationToken cancellationToken)
        {
            var rows = await query
                .Select(p => new
                {
                    Dto = new StoreProductListDto
                    {
                        Id = p.Id,
                        Name = p.Name,
                        Slug = p.Slug,
                        Type = p.Type,
                        BrandName = p.Brand != null && p.Brand.IsActive ? p.Brand.Name : null,
                        BrandSlug = p.Brand != null && p.Brand.IsActive ? p.Brand.Slug : null,
                        MinPrice = p.Variants.Where(v => v.IsActive).Min(v => v.Price),
                        MaxPrice = p.Variants.Where(v => v.IsActive).Max(v => v.Price),
                        InStock = p.Type == ProductType.Downloadable || p.Variants.Any(v => v.IsActive && v.StockQuantity > 0),
                        ImageMediaId = p.Images.OrderByDescending(i => i.IsMain).ThenBy(i => i.DisplayOrder).Select(i => (Guid?)i.MediaId).FirstOrDefault(),
                        ImageAlt = p.Images.OrderByDescending(i => i.IsMain).ThenBy(i => i.DisplayOrder).Select(i => i.AltText).FirstOrDefault(),
                        CreatedAt = p.CreatedAt
                    },
                    FallbackId = p.Variants
                        .Where(v => v.IsActive && !v.UseProductImages)
                        .SelectMany(v => v.Images)
                        .OrderByDescending(i => i.IsMain)
                        .ThenBy(i => i.DisplayOrder)
                        .Select(i => (Guid?)i.MediaId)
                        .FirstOrDefault(),
                    FallbackAlt = p.Variants
                        .Where(v => v.IsActive && !v.UseProductImages)
                        .SelectMany(v => v.Images)
                        .OrderByDescending(i => i.IsMain)
                        .ThenBy(i => i.DisplayOrder)
                        .Select(i => i.AltText)
                        .FirstOrDefault()
                })
                .ToListAsync(cancellationToken);

            return rows.Select(r =>
            {
                if (r.Dto.ImageMediaId == null && r.FallbackId != null)
                {
                    r.Dto.ImageMediaId = r.FallbackId;
                    r.Dto.ImageAlt = r.FallbackAlt;
                }

                return r.Dto;
            }).ToList();
        }

        public async Task<List<StoreProductListDto>> GetBlockProductsAsync(string mode, IReadOnlyList<int> productIds, int? categoryId, int count, CancellationToken cancellationToken = default)
        {
            var take = Math.Clamp(count, 1, 24);

            var query = VisibleProducts();

            if (mode == "featured")
            {
                var ids = productIds.Distinct().Take(take).ToList();

                var cards = await ToCardsAsync(query.Where(p => ids.Contains(p.Id)), cancellationToken);

                return cards.OrderBy(c => ids.IndexOf(c.Id)).ToList();
            }

            if (mode == "category")
            {
                if (categoryId == null)
                {
                    return [];
                }

                var (tree, visible) = await LoadVisibleCategoriesAsync(cancellationToken);

                if (!visible.Contains(categoryId.Value))
                {
                    return [];
                }

                var ids = tree.GetDescendantIds(categoryId.Value).Where(visible.Contains).ToList();

                ids.Add(categoryId.Value);

                query = query.Where(p => p.Categories.Any(c => ids.Contains(c.Id)));
            }

            return await ToCardsAsync(query.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id).Take(take), cancellationToken);
        }

        public async Task<StoreProductDto> GetProductAsync(string slug, CancellationToken cancellationToken = default)
        {
            var value = slug.Trim();

            var product = await VisibleProducts()
                .Where(p => p.Slug == value)
                .Select(p => new StoreProductDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    Slug = p.Slug,
                    Description = p.Description,
                    Type = p.Type,
                    Brand = p.Brand != null && p.Brand.IsActive
                        ? new StoreBrandRefDto { Id = p.Brand.Id, Name = p.Brand.Name, Slug = p.Brand.Slug }
                        : null,
                    Categories = p.Categories
                        .Where(c => c.IsActive)
                        .OrderBy(c => c.Name)
                        .Select(c => new StoreCategoryRefDto { Id = c.Id, Name = c.Name, Slug = c.Slug })
                        .ToList(),
                    InStock = p.Type == ProductType.Downloadable || p.Variants.Any(v => v.IsActive && v.StockQuantity > 0),
                    DownloadLimit = p.Type == ProductType.Downloadable ? p.DownloadLimit : null,
                    DownloadExpiryDays = p.Type == ProductType.Downloadable ? p.DownloadExpiryDays : null,
                    Images = p.Images
                        .OrderByDescending(i => i.IsMain)
                        .ThenBy(i => i.DisplayOrder)
                        .ThenBy(i => i.Id)
                        .Select(i => new StoreImageDto { MediaId = i.MediaId, Alt = i.AltText, IsMain = i.IsMain })
                        .ToList(),
                    Variants = p.Variants
                        .Where(v => v.IsActive)
                        .OrderBy(v => v.Price)
                        .ThenBy(v => v.Id)
                        .Select(v => new StoreVariantDto
                        {
                            Id = v.Id,
                            Sku = v.SKU,
                            Price = v.Price,
                            InStock = p.Type == ProductType.Downloadable || v.StockQuantity > 0,
                            MaxQuantity = p.Type == ProductType.Downloadable ? 1 : (v.StockQuantity > MaxQuantity ? MaxQuantity : v.StockQuantity),
                            Description = v.UseProductDescription ? p.Description : v.Description,
                            UseProductImages = v.UseProductImages,
                            Attributes = v.AttributeValues
                                .OrderBy(a => a.ProductAttribute.Name)
                                .Select(a => new StoreAttributeValueDto
                                {
                                    Name = a.ProductAttribute.Name,
                                    Code = a.ProductAttribute.Code,
                                    IsColor = a.ProductAttribute.IsColor,
                                    Value = a.Value,
                                    ColorCode = a.ColorCode
                                })
                                .ToList(),
                            Images = v.Images
                                .OrderByDescending(i => i.IsMain)
                                .ThenBy(i => i.DisplayOrder)
                                .ThenBy(i => i.Id)
                                .Select(i => new StoreImageDto { MediaId = i.MediaId, Alt = i.AltText, IsMain = i.IsMain })
                                .ToList()
                        })
                        .ToList(),
                    MetaTitle = p.MetaTitle,
                    MetaDescription = p.MetaDescription,
                    CanonicalUrl = p.CanonicalUrl,
                    NoIndex = p.NoIndex,
                    CreatedAt = p.CreatedAt,
                    UpdatedAt = p.UpdatedAt
                })
                .AsSplitQuery()
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundException("محصول مورد نظر یافت نشد.");

            var (tree, visible) = await LoadVisibleCategoriesAsync(cancellationToken);

            product.Categories = product.Categories.Where(c => visible.Contains(c.Id)).ToList();

            foreach (var variant in product.Variants)
            {
                if (variant.UseProductImages)
                {
                    variant.Images = product.Images;
                }
            }

            foreach (var variant in product.Variants)
            {
                variant.IsPurchasable = variant.InStock && variant.MaxQuantity > 0;
            }

            product.IsPurchasable = product.Variants.Any(v => v.IsPurchasable);

            product.MinPrice = product.Variants.Min(v => v.Price);
            product.MaxPrice = product.Variants.Max(v => v.Price);

            return product;
        }

        private IQueryable<StoreBrandDto> BrandQuery()
        {
            return _context.Brands
                .AsNoTracking()
                .Where(b => b.IsActive)
                .Select(b => new StoreBrandDto
                {
                    Id = b.Id,
                    Name = b.Name,
                    Slug = b.Slug,
                    Description = b.Description,
                    LogoMediaId = b.LogoMediaId,
                    LogoAlt = b.LogoAlt,
                    ProductCount = b.Products.Count(p => p.IsActive && p.Variants.Any(v => v.IsActive) && (p.Type != ProductType.Downloadable || p.Files.Any())),
                    MetaTitle = b.MetaTitle,
                    MetaDescription = b.MetaDescription,
                    CanonicalUrl = b.CanonicalUrl,
                    NoIndex = b.NoIndex
                });
        }

        public async Task<IReadOnlyList<StoreBrandDto>> GetBrandsAsync(CancellationToken cancellationToken = default)
            => await BrandQuery().OrderBy(b => b.Name).ThenBy(b => b.Id).ToListAsync(cancellationToken);

        public async Task<StoreBrandDto> GetBrandAsync(string slug, CancellationToken cancellationToken = default)
        {
            var value = slug.Trim();

            return await BrandQuery().FirstOrDefaultAsync(b => b.Slug == value, cancellationToken)
                ?? throw new NotFoundException("برند مورد نظر یافت نشد.");
        }

        private async Task<List<StoreCategoryDto>> LoadCategoriesAsync(CancellationToken cancellationToken)
        {
            var (_, visible) = await LoadVisibleCategoriesAsync(cancellationToken);

            var rows = await _context.Categories
                .AsNoTracking()
                .Where(c => c.IsActive)
                .Select(c => new StoreCategoryDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    Slug = c.Slug,
                    Description = c.Description,
                    ImageMediaId = c.ImageMediaId,
                    ImageAlt = c.ImageAlt,
                    ParentId = c.ParentCategoryId,
                    ProductCount = c.Products.Count(p => p.IsActive && p.Variants.Any(v => v.IsActive) && (p.Type != ProductType.Downloadable || p.Files.Any())),
                    MetaTitle = c.MetaTitle,
                    MetaDescription = c.MetaDescription,
                    CanonicalUrl = c.CanonicalUrl,
                    NoIndex = c.NoIndex
                })
                .OrderBy(c => c.Name)
                .ThenBy(c => c.Id)
                .ToListAsync(cancellationToken);

            return rows.Where(c => visible.Contains(c.Id)).ToList();
        }

        public async Task<List<StoreCategoryDto>> GetBlockCategoriesAsync(string mode, IReadOnlyList<int> categoryIds, int count, CancellationToken cancellationToken = default)
        {
            var take = Math.Clamp(count, 1, 24);

            var rows = await LoadCategoriesAsync(cancellationToken);

            if (mode == "featured")
            {
                var byId = rows.ToDictionary(c => c.Id);

                return categoryIds.Where(byId.ContainsKey).Select(id => byId[id]).Take(take).ToList();
            }

            var ids = rows.Select(c => c.Id).ToHashSet();

            return rows.Where(c => c.ParentId == null || !ids.Contains(c.ParentId.Value)).Take(take).ToList();
        }

        public async Task<IReadOnlyList<StoreCategoryDto>> GetCategoryTreeAsync(CancellationToken cancellationToken = default)
        {
            var rows = await LoadCategoriesAsync(cancellationToken);

            var byId = rows.ToDictionary(c => c.Id);

            var roots = new List<StoreCategoryDto>();

            foreach (var row in rows)
            {
                if (row.ParentId is int parent && byId.TryGetValue(parent, out var parentRow))
                {
                    parentRow.Children.Add(row);
                }
                else
                {
                    roots.Add(row);
                }
            }

            return roots;
        }

        public async Task<StoreCategoryDto> GetCategoryAsync(string slug, CancellationToken cancellationToken = default)
        {
            var value = slug.Trim();

            var rows = await LoadCategoriesAsync(cancellationToken);

            var category = rows.FirstOrDefault(c => c.Slug == value)
                ?? throw new NotFoundException("دسته‌بندی مورد نظر یافت نشد.");

            var byId = rows.ToDictionary(c => c.Id);

            foreach (var row in rows.Where(r => r.ParentId.HasValue && byId.ContainsKey(r.ParentId.Value)))
            {
                byId[row.ParentId!.Value].Children.Add(row);
            }

            return category;
        }
    }
}
