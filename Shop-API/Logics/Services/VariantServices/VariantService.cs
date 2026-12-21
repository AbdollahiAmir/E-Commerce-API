using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Shop_API.Constants;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.DTOs.VariantDTOs;
using Shop_API.Data;
using Shop_API.Exceptions;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.ProductHelpers;
using Shop_API.Logics.Helpers.VariantHelpers;
using Shop_API.Logics.IServices.IAuthServices;
using Shop_API.Logics.IServices.IMediaServices;
using Shop_API.Logics.IServices.IProductServices;
using Shop_API.Logics.IServices.IVariantServices;
using Shop_API.Models.AttributeModels;
using Shop_API.Models.ProductModels;
using Shop_API.Models.VariantModels;

namespace Shop_API.Logics.Services.VariantServices
{
    public class VariantService : IVariantService
    {
        private const int MaxPageSize = 100;
        private const int SkuMaxLength = 100;
        private const int ValueMaxLength = 150;
        private const int MaxAttributesPerVariant = 10;
        private const decimal MaxPrice = 1_000_000_000_000m;
        private const string CombinationIndexName = "IX_ProductVariants_ProductId_CombinationKey";
        private const string CombinationExistsMessage = "برای این محصول نوعی با همین ترکیب ویژگی‌ها وجود دارد.";
        private const string ReferenceDeletedMessage = "محصول یا ویژگی انتخاب‌شده هم‌زمان حذف شد. لطفاً دوباره تلاش کنید.";
        private const string DeleteBlockedMessage = "این نوع محصول به داده‌ی دیگری وابسته است و قابل حذف نیست.";

        private sealed record ResolvedAttribute(int AttributeId, string Value, string? ColorCode);

        private readonly AppDbContext _context;
        private readonly IMediaService _mediaService;
        private readonly ICurrentUser _currentUser;

        public VariantService(AppDbContext context, IMediaService mediaService, ICurrentUser currentUser)
        {
            _context = context;
            _mediaService = mediaService;
            _currentUser = currentUser;
        }

        private Task<ProductType> GetProductTypeAsync(int productId, CancellationToken cancellationToken)
        {
            return _context.Products.Where(p => p.Id == productId).Select(p => p.Type).FirstAsync(cancellationToken);
        }

        private static string? NormalizeDescription(string? description)
        {
            var value = description?.Trim();

            return string.IsNullOrEmpty(value) ? null : value;
        }

        private static void EnsureDescriptionAllowed(bool useProductDescription, string? description)
        {
            if (useProductDescription && description != null)
            {
                throw new ArgumentException("وقتی توضیحات از محصول ارث می‌رسد، نمی‌توان توضیحات اختصاصی ثبت کرد.");
            }
        }

        private async Task<int> LockOwnerProductAsync(int variantId, CancellationToken cancellationToken)
        {
            var productId = await _context.ProductVariants
                .Where(v => v.Id == variantId)
                .Select(v => (int?)v.ProductId)
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundException("نوع محصول مورد نظر یافت نشد.");

            await _context.LockProductAsync(productId, cancellationToken);

            return productId;
        }

        internal static string NormalizeSku(string? sku)
        {
            var value = (sku ?? string.Empty).Trim().ToUpperInvariant();

            if (value.Length == 0 || value.Length > SkuMaxLength || !char.IsAsciiLetterOrDigit(value[0]) || !value.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_' or '-'))
            {
                throw new ArgumentException("SKU فقط می‌تواند شامل حروف انگلیسی، عدد و نشانه‌های . _ - باشد و باید با حرف یا عدد شروع شود.");
            }

            return value;
        }

        private static string GenerateSku()
        {
            return "SKU-" + Guid.NewGuid().ToString("N")[..10].ToUpperInvariant();
        }

        public async Task<string> GenerateUniqueSkuAsync(ISet<string>? reserved, CancellationToken cancellationToken)
        {
            for (var attempt = 0; attempt < 10; attempt++)
            {
                var candidate = GenerateSku();

                if (reserved != null && reserved.Contains(candidate))
                {
                    continue;
                }

                if (!await _context.ProductVariants.AnyAsync(v => v.SKU == candidate, cancellationToken))
                {
                    return candidate;
                }
            }

            throw new ConflictException("تولید SKU یکتا ممکن نشد. لطفاً دوباره تلاش کنید.");
        }

        internal static decimal ValidatePrice(decimal price)
        {
            if (price < 0 || price > MaxPrice)
            {
                throw new ArgumentException("قیمت باید بین صفر و یک تریلیون باشد.");
            }

            if (decimal.Round(price, 2) != price)
            {
                throw new ArgumentException("قیمت حداکثر می‌تواند دو رقم اعشار داشته باشد.");
            }

            return price;
        }

        internal static int ValidateStock(int stock)
        {
            if (stock < 0)
            {
                throw new ArgumentException("موجودی نمی‌تواند منفی باشد.");
            }

            return stock;
        }

        private static bool IsValidHexColor(string color)
        {
            return color.Length == 7 && color[0] == '#' && color.Skip(1).All(char.IsAsciiHexDigit);
        }

        private static byte[] BuildKey(IEnumerable<ResolvedAttribute> attributes)
        {
            return VariantCombinationKey.Build(attributes.Select(a => (a.AttributeId, a.Value)));
        }

        private async Task<List<ResolvedAttribute>> ResolveAttributesAsync(List<VariantAttributeInputDto> inputs, IEnumerable<VariantAttribute>? existing, CancellationToken cancellationToken)
        {
            if (inputs.Count > MaxAttributesPerVariant)
            {
                throw new ArgumentException($"هر نوع محصول حداکثر می‌تواند {MaxAttributesPerVariant} ویژگی داشته باشد.");
            }

            var ids = inputs.Select(i => i.AttributeId).ToList();

            if (ids.Distinct().Count() != ids.Count)
            {
                throw new ArgumentException("یک ویژگی نمی‌تواند بیش از یک‌بار برای یک نوع محصول ثبت شود.");
            }

            var attributes = await _context.ProductAttributes.AsNoTracking().Where(a => ids.Contains(a.Id)).ToDictionaryAsync(a => a.Id, cancellationToken);

            var result = new List<ResolvedAttribute>();

            foreach (var input in inputs)
            {
                if (!attributes.TryGetValue(input.AttributeId, out var attribute))
                {
                    throw new ArgumentException("یک یا چند ویژگی انتخاب‌شده یافت نشد.");
                }

                var value = input.Value?.Trim() ?? string.Empty;

                if (value.Length == 0)
                {
                    throw new ArgumentException($"مقدار ویژگی «{attribute.Name}» نمی‌تواند خالی باشد.");
                }

                if (value.Length > ValueMaxLength)
                {
                    throw new ArgumentException($"مقدار ویژگی «{attribute.Name}» نباید بیشتر از {ValueMaxLength} کاراکتر باشد.");
                }

                var colorCode = string.IsNullOrWhiteSpace(input.ColorCode) ? null : input.ColorCode.Trim().ToUpperInvariant();

                if (!attribute.IsActive)
                {
                    var retained = existing != null && existing.Any(e => e.ProductAttributeId == attribute.Id && e.Value == value && e.ColorCode == colorCode);

                    if (!retained)
                    {
                        throw new ArgumentException($"ویژگی «{attribute.Name}» غیرفعال است و برای این نوع محصول قابل استفاده نیست.");
                    }
                }

                if (attribute.IsColor && colorCode == null)
                {
                    throw new ArgumentException($"برای ویژگی رنگی «{attribute.Name}» کد رنگ الزامی است.");
                }

                if (!attribute.IsColor && colorCode != null)
                {
                    throw new ArgumentException($"کد رنگ فقط برای ویژگی‌های رنگی مجاز است و «{attribute.Name}» رنگی نیست.");
                }

                if (colorCode != null && !IsValidHexColor(colorCode))
                {
                    throw new ArgumentException("کد رنگ باید به شکل #RRGGBB باشد (مثلاً #FF0000).");
                }

                result.Add(new ResolvedAttribute(attribute.Id, value, colorCode));
            }

            return result;
        }

        private async Task EnsureCombinationUniqueAsync(int productId, int? excludeVariantId, byte[] key, CancellationToken cancellationToken)
        {
            var exists = await _context.ProductVariants.AsNoTracking().AnyAsync(v => v.ProductId == productId && v.CombinationKey == key && (excludeVariantId == null || v.Id != excludeVariantId), cancellationToken);

            if (exists)
            {
                throw new ConflictException(CombinationExistsMessage);
            }
        }

        private async Task SaveAsync(string foreignKeyConflictMessage, CancellationToken cancellationToken)
        {
            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new ConflictException("این نوع محصول هم‌زمان توسط عملیات دیگری تغییر کرده است. لطفاً دوباره تلاش کنید.");
            }
            catch (DbUpdateException exception) when (exception.GetBaseException() is SqlException { Number: 2601 or 2627 } sqlException)
            {
                if (sqlException.Message.Contains(CombinationIndexName, StringComparison.OrdinalIgnoreCase))
                {
                    throw new ConflictException(CombinationExistsMessage);
                }

                throw new ConflictException("این SKU هم‌زمان توسط نوع دیگری ثبت شد. لطفاً دوباره تلاش کنید.");
            }
            catch (DbUpdateException exception) when (exception.GetBaseException() is SqlException { Number: 547 })
            {
                throw new ConflictException(foreignKeyConflictMessage);
            }
        }

        private async Task<VariantDto> GetRequiredDtoAsync(int id, CancellationToken cancellationToken)
        {
            return await GetByIdAsync(id, cancellationToken) ?? throw new NotFoundException("نوع محصول مورد نظر یافت نشد.");
        }

        public async Task<VariantDto> CreateAsync(CreateVariantDto dto, CancellationToken cancellationToken = default)
        {
            if (dto.IsActive)
            {
                await _currentUser.EnsureCanActivateAsync(cancellationToken);
            }

            var explicitSku = string.IsNullOrWhiteSpace(dto.Sku) ? null : NormalizeSku(dto.Sku);

            var price = ValidatePrice(dto.Price ?? throw new ArgumentException("قیمت الزامی است."));

            var stock = ValidateStock(dto.StockQuantity);

            var description = NormalizeDescription(dto.Description);

            EnsureDescriptionAllowed(dto.UseProductDescription, description);

            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                await _context.LockProductAsync(dto.ProductId, cancellationToken);
            }
            catch (NotFoundException)
            {
                throw new ArgumentException("محصول انتخاب‌شده یافت نشد.");
            }

            if (await GetProductTypeAsync(dto.ProductId, cancellationToken) != ProductType.Variable)
            {
                throw new ConflictException("محصول ساده یا دانلودی تنوع ندارد.");
            }

            string sku;

            if (explicitSku == null)
            {
                sku = await GenerateUniqueSkuAsync(null, cancellationToken);
            }
            else
            {
                sku = explicitSku;

                if (await _context.ProductVariants.AnyAsync(v => v.SKU == sku, cancellationToken))
                {
                    throw new ConflictException("این SKU قبلاً ثبت شده است.");
                }
            }

            var attributes = await ResolveAttributesAsync(dto.Attributes ?? [], null, cancellationToken);

            var key = BuildKey(attributes);

            await EnsureCombinationUniqueAsync(dto.ProductId, null, key, cancellationToken);

            var variant = new ProductVariant
            {
                ProductId = dto.ProductId,
                SKU = sku,
                Description = description,
                UseProductDescription = dto.UseProductDescription,
                UseProductImages = dto.UseProductImages,
                Price = price,
                CostPrice = dto.CostPrice.HasValue ? ValidatePrice(dto.CostPrice.Value) : null,
                StockQuantity = stock,
                IsActive = dto.IsActive,
                CombinationKey = key,
                CreatedAt = DateTime.UtcNow
            };

            foreach (var item in attributes)
            {
                variant.AttributeValues.Add(new VariantAttribute
                {
                    ProductAttributeId = item.AttributeId,
                    Value = item.Value,
                    ColorCode = item.ColorCode
                });
            }

            _context.ProductVariants.Add(variant);

            await SaveAsync(ReferenceDeletedMessage, cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return await GetRequiredDtoAsync(variant.Id, cancellationToken);
        }

        public async Task<List<ProductVariant>> BuildVariantsAsync(IReadOnlyList<CreateVariantDto> items, CancellationToken cancellationToken = default)
        {
            var result = new List<ProductVariant>();

            if (items.Count == 0)
            {
                return result;
            }

            if (items.Any(i => i.IsActive))
            {
                await _currentUser.EnsureCanActivateAsync(cancellationToken);
            }

            var explicitSkus = items.Where(i => !string.IsNullOrWhiteSpace(i.Sku)).Select(i => NormalizeSku(i.Sku)).ToList();

            if (explicitSkus.Distinct().Count() != explicitSkus.Count)
            {
                throw new ConflictException("SKU تکراری در فهرست تنوع‌ها وجود دارد.");
            }

            if (explicitSkus.Count > 0 && await _context.ProductVariants.AnyAsync(v => explicitSkus.Contains(v.SKU), cancellationToken))
            {
                throw new ConflictException("یکی از SKUها قبلاً ثبت شده است.");
            }

            var used = new HashSet<string>(explicitSkus);

            var keys = new HashSet<string>();

            foreach (var item in items)
            {
                var price = ValidatePrice(item.Price ?? throw new ArgumentException("قیمت هر نوع الزامی است."));

                var stock = ValidateStock(item.StockQuantity);

                var description = NormalizeDescription(item.Description);

                EnsureDescriptionAllowed(item.UseProductDescription, description);

                string sku;

                if (string.IsNullOrWhiteSpace(item.Sku))
                {
                    sku = await GenerateUniqueSkuAsync(used, cancellationToken);

                    used.Add(sku);
                }
                else
                {
                    sku = NormalizeSku(item.Sku);
                }

                var attributes = await ResolveAttributesAsync(item.Attributes ?? [], null, cancellationToken);

                if (attributes.Count == 0 && items.Count > 1)
                {
                    throw new ArgumentException("وقتی چند نوع تعریف می‌شود، هر نوع باید حداقل یک ویژگی داشته باشد.");
                }

                var key = BuildKey(attributes);

                if (!keys.Add(Convert.ToHexString(key)))
                {
                    throw new ConflictException("در فهرست تنوع‌ها، ترکیب ویژگی تکراری وجود دارد.");
                }

                var variant = new ProductVariant
                {
                    SKU = sku,
                    Description = description,
                    UseProductDescription = item.UseProductDescription,
                    UseProductImages = item.UseProductImages,
                    Price = price,
                    CostPrice = item.CostPrice.HasValue ? ValidatePrice(item.CostPrice.Value) : null,
                    StockQuantity = stock,
                    IsActive = item.IsActive,
                    CombinationKey = key,
                    CreatedAt = DateTime.UtcNow
                };

                foreach (var attribute in attributes)
                {
                    variant.AttributeValues.Add(new VariantAttribute
                    {
                        ProductAttributeId = attribute.AttributeId,
                        Value = attribute.Value,
                        ColorCode = attribute.ColorCode
                    });
                }

                result.Add(variant);
            }

            return result;
        }

        public async Task<List<VariantDto>> CreateBatchAsync(int productId, List<CreateVariantDto> items, CancellationToken cancellationToken = default)
        {
            if (items == null || items.Count == 0 || items.Count > 100)
            {
                throw new ArgumentException("تعداد تنوع‌ها باید بین ۱ تا ۱۰۰ باشد.");
            }

            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                await _context.LockProductAsync(productId, cancellationToken);
            }
            catch (NotFoundException)
            {
                throw new ArgumentException("محصول انتخاب‌شده یافت نشد.");
            }

            if (await GetProductTypeAsync(productId, cancellationToken) != ProductType.Variable)
            {
                throw new ConflictException("محصول ساده یا دانلودی تنوع ندارد.");
            }

            var variants = await BuildVariantsAsync(items, cancellationToken);

            var existingKeys = await _context.ProductVariants.AsNoTracking().Where(v => v.ProductId == productId).Select(v => v.CombinationKey).ToListAsync(cancellationToken);

            var existing = existingKeys.Select(Convert.ToHexString).ToHashSet();

            foreach (var variant in variants)
            {
                if (existing.Contains(Convert.ToHexString(variant.CombinationKey)))
                {
                    throw new ConflictException(CombinationExistsMessage);
                }

                variant.ProductId = productId;

                _context.ProductVariants.Add(variant);
            }

            await SaveAsync(ReferenceDeletedMessage, cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            var ids = variants.Select(v => v.Id).ToList();

            var dtos = new List<VariantDto>();

            foreach (var id in ids)
            {
                dtos.Add(await GetRequiredDtoAsync(id, cancellationToken));
            }

            return dtos;
        }

        public async Task<PagedResult<VariantListDto>> GetPagedAsync(int page, int pageSize, string? search, int? productId, bool? isActive, CancellationToken cancellationToken = default)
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

            var query = _context.ProductVariants.AsNoTracking();

            var term = search?.Trim();

            if (!string.IsNullOrEmpty(term))
            {
                query = query.Where(v => v.SKU.Contains(term));
            }

            if (productId.HasValue)
            {
                query = query.Where(v => v.ProductId == productId.Value);
            }

            if (isActive.HasValue)
            {
                query = query.Where(v => v.IsActive == isActive.Value);
            }

            var totalCount = await query.CountAsync(cancellationToken);

            var items = await query.OrderByDescending(v => v.CreatedAt).ThenByDescending(v => v.Id).Skip((int)skip).Take(pageSize).Select(v => new VariantListDto
            {
                Id = v.Id,
                ProductId = v.ProductId,
                ProductName = v.Product.Name,
                Sku = v.SKU,
                Price = v.Price,
                StockQuantity = v.StockQuantity,
                IsActive = v.IsActive
            }).ToListAsync(cancellationToken);

            return new PagedResult<VariantListDto>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        public async Task<VariantDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var result = await _context.ProductVariants.AsNoTracking().Where(v => v.Id == id).Select(v => new VariantDto
            {
                Id = v.Id,
                RowVersion = v.RowVersion,
                ProductId = v.ProductId,
                ProductName = v.Product.Name,
                Sku = v.SKU,
                Description = v.UseProductDescription ? v.Product.Description : v.Description,
                UseProductDescription = v.UseProductDescription,
                UseProductImages = v.UseProductImages,
                Price = v.Price,
                CostPrice = v.CostPrice,
                StockQuantity = v.StockQuantity,
                IsActive = v.IsActive,
                Attributes = v.AttributeValues.OrderBy(a => a.ProductAttribute.Name).Select(a => new VariantAttributeValueDto
                {
                    AttributeId = a.ProductAttributeId,
                    AttributeName = a.ProductAttribute.Name,
                    AttributeCode = a.ProductAttribute.Code,
                    IsColor = a.ProductAttribute.IsColor,
                    Value = a.Value,
                    ColorCode = a.ColorCode
                }).ToList(),
                CreatedAt = v.CreatedAt,
                UpdatedAt = v.UpdatedAt
            }).FirstOrDefaultAsync(cancellationToken);

            if (result != null && !await _currentUser.HasPermissionAsync(Permissions.Products.Edit, cancellationToken))
            {
                result.CostPrice = null;
            }

            return result;
        }

        public async Task<VariantDto> EditAsync(int id, EditVariantDto dto, CancellationToken cancellationToken = default)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            await LockOwnerProductAsync(id, cancellationToken);

            var variant = await _context.ProductVariants.Include(v => v.AttributeValues).FirstOrDefaultAsync(v => v.Id == id, cancellationToken)
                ?? throw new NotFoundException("نوع محصول مورد نظر یافت نشد.");

            RowVersionGuard.EnsureCurrent(variant.RowVersion, dto.RowVersion);

            var productType = await GetProductTypeAsync(variant.ProductId, cancellationToken);

            if (productType != ProductType.Variable && dto.Attributes is { Count: > 0 })
            {
                throw new ArgumentException("محصول ساده یا دانلودی ویژگی تنوع ندارد.");
            }

            if (productType == ProductType.Downloadable && dto.StockQuantity.HasValue)
            {
                throw new ArgumentException("محصول دانلودی موجودی ندارد.");
            }

            if (dto.CostPrice.HasValue && dto.RemoveCostPrice)
            {
                throw new ArgumentException("نمی‌توان هم‌زمان قیمت تمام‌شده را تعیین و حذف کرد.");
            }

            var changed = false;

            if (dto.CostPrice.HasValue || dto.RemoveCostPrice)
            {
                var cost = dto.CostPrice.HasValue ? ValidatePrice(dto.CostPrice.Value) : (decimal?)null;

                if (cost != variant.CostPrice)
                {
                    variant.CostPrice = cost;

                    changed = true;
                }
            }

            if (dto.Sku != null)
            {
                var sku = NormalizeSku(dto.Sku);

                if (sku != variant.SKU)
                {
                    var skuExists = await _context.ProductVariants.AnyAsync(v => v.SKU == sku && v.Id != variant.Id, cancellationToken);

                    if (skuExists)
                    {
                        throw new ConflictException("این SKU قبلاً برای نوع دیگری ثبت شده است.");
                    }

                    variant.SKU = sku;

                    changed = true;
                }
            }

            var useProductDescription = dto.UseProductDescription ?? variant.UseProductDescription;

            EnsureDescriptionAllowed(useProductDescription, NormalizeDescription(dto.Description));

            if (useProductDescription != variant.UseProductDescription)
            {
                variant.UseProductDescription = useProductDescription;

                changed = true;
            }

            if (dto.UseProductImages.HasValue && dto.UseProductImages.Value != variant.UseProductImages)
            {
                variant.UseProductImages = dto.UseProductImages.Value;

                changed = true;
            }

            if (dto.Description != null && !useProductDescription)
            {
                var description = NormalizeDescription(dto.Description);

                if (description != variant.Description)
                {
                    variant.Description = description;

                    changed = true;
                }
            }

            if (dto.Price.HasValue)
            {
                var price = ValidatePrice(dto.Price.Value);

                if (price != variant.Price)
                {
                    variant.Price = price;

                    changed = true;
                }
            }

            if (dto.StockQuantity.HasValue)
            {
                var stock = ValidateStock(dto.StockQuantity.Value);

                if (stock != variant.StockQuantity)
                {
                    variant.StockQuantity = stock;

                    changed = true;
                }
            }

            if (dto.IsActive.HasValue && dto.IsActive.Value != variant.IsActive)
            {
                await _currentUser.EnsureCanActivateAsync(cancellationToken);

                variant.IsActive = dto.IsActive.Value;

                changed = true;
            }

            if (dto.Attributes != null)
            {
                var attributes = await ResolveAttributesAsync(dto.Attributes, variant.AttributeValues, cancellationToken);

                var key = BuildKey(attributes);

                if (!key.AsSpan().SequenceEqual(variant.CombinationKey))
                {
                    await EnsureCombinationUniqueAsync(variant.ProductId, variant.Id, key, cancellationToken);

                    variant.CombinationKey = key;

                    changed = true;
                }

                var desiredIds = attributes.Select(a => a.AttributeId).ToHashSet();

                foreach (var removed in variant.AttributeValues.Where(v => !desiredIds.Contains(v.ProductAttributeId)).ToList())
                {
                    _context.VariantAttributes.Remove(removed);

                    changed = true;
                }

                foreach (var item in attributes)
                {
                    var existing = variant.AttributeValues.FirstOrDefault(v => v.ProductAttributeId == item.AttributeId);

                    if (existing == null)
                    {
                        variant.AttributeValues.Add(new VariantAttribute
                        {
                            ProductAttributeId = item.AttributeId,
                            Value = item.Value,
                            ColorCode = item.ColorCode
                        });

                        changed = true;
                    }
                    else if (existing.Value != item.Value || existing.ColorCode != item.ColorCode)
                    {
                        existing.Value = item.Value;
                        existing.ColorCode = item.ColorCode;

                        changed = true;
                    }
                }
            }

            if (changed)
            {
                variant.UpdatedAt = DateTime.UtcNow;

                await SaveAsync(ReferenceDeletedMessage, cancellationToken);

                await _context.DeactivateIfNoActiveVariantAsync(variant.ProductId, cancellationToken);

                await transaction.CommitAsync(cancellationToken);
            }

            return await GetRequiredDtoAsync(variant.Id, cancellationToken);
        }

        public async Task<VariantDto> AdjustStockAsync(int id, int delta, CancellationToken cancellationToken = default)
        {
            if (delta == 0)
            {
                throw new ArgumentException("مقدار تغییر موجودی نمی‌تواند صفر باشد.");
            }

            if (delta == int.MinValue)
            {
                throw new ArgumentException("مقدار تغییر موجودی معتبر نیست.");
            }

            var now = DateTime.UtcNow;

            if (await _context.ProductVariants.AnyAsync(v => v.Id == id && v.Product.Type == ProductType.Downloadable, cancellationToken))
            {
                throw new ConflictException("محصول دانلودی موجودی ندارد.");
            }

            var query = _context.ProductVariants.Where(v => v.Id == id);

            query = delta > 0
                ? query.Where(v => v.StockQuantity <= int.MaxValue - delta)
                : query.Where(v => v.StockQuantity >= -delta);

            var updated = await query.ExecuteUpdateAsync(setters => setters
                .SetProperty(v => v.StockQuantity, v => v.StockQuantity + delta)
                .SetProperty(v => v.UpdatedAt, (DateTime?)now), cancellationToken);

            if (updated == 0)
            {
                if (!await _context.ProductVariants.AnyAsync(v => v.Id == id, cancellationToken))
                {
                    throw new NotFoundException("نوع محصول مورد نظر یافت نشد.");
                }

                throw new ConflictException(delta < 0 ? "موجودی کافی نیست." : "موجودی از حد مجاز بیشتر می‌شود.");
            }

            return await GetRequiredDtoAsync(id, cancellationToken);
        }

        public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            var productId = await LockOwnerProductAsync(id, cancellationToken);

            var variant = await _context.ProductVariants.FirstOrDefaultAsync(v => v.Id == id, cancellationToken) ?? throw new NotFoundException("نوع محصول مورد نظر یافت نشد.");

            if (await GetProductTypeAsync(productId, cancellationToken) != ProductType.Variable)
            {
                throw new ConflictException("تنوع پیش‌فرض محصول ساده یا دانلودی قابل حذف نیست. خود محصول را حذف کنید.");
            }

            var mediaIds = await _context.ProductVariantImages
                .AsNoTracking()
                .Where(i => i.ProductVariantId == id)
                .Select(i => i.MediaId)
                .ToListAsync(cancellationToken);

            _context.ProductVariants.Remove(variant);

            await SaveAsync(DeleteBlockedMessage, cancellationToken);

            await _context.DeactivateIfNoActiveVariantAsync(productId, cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            if (mediaIds.Count > 0)
            {
                await _mediaService.DeleteIfUnusedAsync(mediaIds);
            }
        }
    }
}
