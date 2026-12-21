using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Shop_API.Constants;
using Shop_API.DTOs.DiscountDTOs;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.Data;
using Shop_API.Exceptions;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.ProductHelpers;
using Shop_API.Logics.IServices.IDiscountServices;
using Shop_API.Models.DiscountModels;
using Shop_API.Models.OrderModels;
using System.Text.RegularExpressions;

namespace Shop_API.Logics.Services.DiscountServices
{
    public class DiscountService : IDiscountService
    {
        private const string NotFoundMessage = "کد تخفیف یافت نشد.";
        private const string InvalidCodeMessage = "کد تخفیف معتبر نیست.";
        private const string DuplicateMessage = "این کد تخفیف قبلاً ثبت شده است.";

        private static readonly Regex CodePattern = new("^[A-Za-z0-9_-]{3,32}$", RegexOptions.Compiled);

        private readonly AppDbContext _context;

        public DiscountService(AppDbContext context)
        {
            _context = context;
        }

        private static string? Normalize(string? code)
        {
            var value = code?.Trim();

            return value != null && CodePattern.IsMatch(value) ? value.ToUpperInvariant() : null;
        }

        private IQueryable<Order> ActiveOrders(int discountId)
        {
            return _context.Orders
                .AsNoTracking()
                .Where(o => o.DiscountId == discountId && o.Status != OrderStatus.Cancelled && o.Status != OrderStatus.Expired);
        }

        private async Task LockAsync(int id, CancellationToken cancellationToken)
        {
            var locked = await _context.Database
                .SqlQuery<int>($"SELECT [Id] AS [Value] FROM [Discounts] WITH (UPDLOCK, ROWLOCK) WHERE [Id] = {id}")
                .ToListAsync(cancellationToken);

            if (locked.Count == 0)
            {
                throw new NotFoundException(NotFoundMessage);
            }
        }

        private async Task<int> GetCustomerRoleIdAsync(CancellationToken cancellationToken)
        {
            return await _context.Roles
                .AsNoTracking()
                .Where(r => r.Name == RoleNames.Customer)
                .Select(r => r.Id)
                .FirstAsync(cancellationToken);
        }

        private async Task<bool> IsCustomerAsync(int userId, CancellationToken cancellationToken)
        {
            var roleIds = await _context.UserRoles
                .AsNoTracking()
                .Where(ur => ur.UserId == userId)
                .Select(ur => ur.RoleId)
                .ToListAsync(cancellationToken);

            if (roleIds.Count != 1)
            {
                return false;
            }

            var roleId = roleIds[0];

            return await _context.Roles
                .AsNoTracking()
                .AnyAsync(r => r.Id == roleId && r.Name == RoleNames.Customer, cancellationToken);
        }

        public async Task<DiscountApplication?> ApplyAsync(int userId, string? code, IReadOnlyList<DiscountLine> lines, bool lockForUse, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                return null;
            }

            var normalized = Normalize(code) ?? throw new ArgumentException(InvalidCodeMessage);

            var discountId = await _context.Discounts
                .AsNoTracking()
                .Where(d => d.Code == normalized)
                .Select(d => (int?)d.Id)
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new ArgumentException(InvalidCodeMessage);

            if (lockForUse)
            {
                await LockAsync(discountId, cancellationToken);
            }

            var discount = await _context.Discounts
                .AsNoTracking()
                .FirstAsync(d => d.Id == discountId, cancellationToken);

            if (!discount.IsActive)
            {
                throw new ArgumentException(InvalidCodeMessage);
            }

            if (!await IsCustomerAsync(userId, cancellationToken))
            {
                throw new ArgumentException("کد تخفیف فقط برای حساب مشتری قابل استفاده است.");
            }

            if (discount.Audience == DiscountAudience.SpecificUsers
                && !await _context.DiscountUsers.AnyAsync(u => u.DiscountId == discountId && u.UserId == userId, cancellationToken))
            {
                throw new ArgumentException(InvalidCodeMessage);
            }

            var now = DateTime.UtcNow;

            if (discount.StartsAt.HasValue && now < discount.StartsAt.Value)
            {
                throw new ArgumentException("زمان استفاده از این کد تخفیف هنوز شروع نشده است.");
            }

            if (discount.EndsAt.HasValue && now > discount.EndsAt.Value)
            {
                throw new ArgumentException("مهلت استفاده از این کد تخفیف به پایان رسیده است.");
            }

            var eligible = lines.ToList();

            if (discount.ProductScope == DiscountProductScope.SelectedProducts)
            {
                var matchedProducts = (await _context.DiscountProducts
                    .AsNoTracking()
                    .Where(p => p.DiscountId == discountId)
                    .Select(p => p.ProductId)
                    .ToListAsync(cancellationToken)).ToHashSet();

                var selectedCategories = await _context.DiscountCategories
                    .AsNoTracking()
                    .Where(c => c.DiscountId == discountId)
                    .Select(c => c.CategoryId)
                    .ToListAsync(cancellationToken);

                var selectedBrands = (await _context.DiscountBrands
                    .AsNoTracking()
                    .Where(b => b.DiscountId == discountId)
                    .Select(b => b.BrandId)
                    .ToListAsync(cancellationToken)).ToHashSet();

                var categoryTree = selectedCategories.Count == 0
                    ? new HashSet<int>()
                    : await ExpandCategoriesAsync(selectedCategories, cancellationToken);

                var lineProductIds = eligible.Select(l => l.ProductId).Distinct().ToList();

                var traits = (selectedBrands.Count == 0 && categoryTree.Count == 0)
                    ? new Dictionary<int, (int? BrandId, List<int> CategoryIds)>()
                    : (await _context.Products
                        .AsNoTracking()
                        .Where(p => lineProductIds.Contains(p.Id))
                        .Select(p => new { p.Id, p.BrandId, CategoryIds = p.Categories.Select(c => c.Id).ToList() })
                        .ToListAsync(cancellationToken))
                        .ToDictionary(p => p.Id, p => (p.BrandId, p.CategoryIds));

                eligible = eligible.Where(l =>
                {
                    if (matchedProducts.Contains(l.ProductId))
                    {
                        return true;
                    }

                    if (!traits.TryGetValue(l.ProductId, out var trait))
                    {
                        return false;
                    }

                    return (trait.BrandId.HasValue && selectedBrands.Contains(trait.BrandId.Value))
                        || trait.CategoryIds.Any(categoryTree.Contains);
                }).ToList();
            }

            if (eligible.Count == 0)
            {
                throw new ArgumentException("این کد تخفیف روی هیچ‌یک از کالاهای سبد شما اعمال نمی‌شود.");
            }

            var eligibleTotal = eligible.Sum(l => l.UnitPrice * l.Quantity);

            if (discount.MinItemsTotal.HasValue && eligibleTotal < discount.MinItemsTotal.Value)
            {
                throw new ArgumentException($"حداقل مبلغ کالاهای مشمول این کد تخفیف {discount.MinItemsTotal.Value:0.##} است.");
            }

            if (discount.TotalUsageLimit.HasValue
                && await ActiveOrders(discountId).CountAsync(cancellationToken) >= discount.TotalUsageLimit.Value)
            {
                throw new ConflictException("ظرفیت استفاده از این کد تخفیف به پایان رسیده است.");
            }

            if (discount.PerUserLimit.HasValue
                && await ActiveOrders(discountId).CountAsync(o => o.UserId == userId, cancellationToken) >= discount.PerUserLimit.Value)
            {
                throw new ConflictException("شما بیش از سقف مجاز از این کد تخفیف استفاده کرده‌اید.");
            }

            var amount = discount.Type == DiscountType.Percentage
                ? Math.Floor(eligibleTotal * discount.Value / 100m)
                : Math.Floor(discount.Value);

            if (discount.Type == DiscountType.Percentage && discount.MaxDiscountAmount.HasValue)
            {
                amount = Math.Min(amount, Math.Floor(discount.MaxDiscountAmount.Value));
            }

            amount = Math.Min(amount, eligibleTotal);

            if (amount <= 0)
            {
                throw new ArgumentException("این کد تخفیف روی سبد شما تخفیفی ایجاد نمی‌کند.");
            }

            return new DiscountApplication(discount.Id, discount.Code, amount, Allocate(eligible, amount, eligibleTotal));
        }

        private async Task<HashSet<int>> ExpandCategoriesAsync(List<int> roots, CancellationToken cancellationToken)
        {
            var edges = await _context.Categories
                .AsNoTracking()
                .Where(c => c.ParentCategoryId != null)
                .Select(c => new { c.Id, ParentId = c.ParentCategoryId!.Value })
                .ToListAsync(cancellationToken);

            var children = edges.ToLookup(e => e.ParentId, e => e.Id);

            var result = new HashSet<int>(roots);

            var queue = new Queue<int>(roots);

            while (queue.Count > 0)
            {
                foreach (var child in children[queue.Dequeue()])
                {
                    if (result.Add(child))
                    {
                        queue.Enqueue(child);
                    }
                }
            }

            return result;
        }

        private static Dictionary<int, decimal> Allocate(List<DiscountLine> eligible, decimal amount, decimal eligibleTotal)
        {
            var ordered = eligible.OrderBy(l => l.VariantId).ToList();

            var result = new Dictionary<int, decimal>();

            var remaining = amount;

            foreach (var line in ordered)
            {
                var lineTotal = line.UnitPrice * line.Quantity;

                var share = Math.Min(remaining, Math.Floor(amount * lineTotal / eligibleTotal));

                result[line.VariantId] = share;

                remaining -= share;
            }

            foreach (var line in ordered)
            {
                if (remaining <= 0)
                {
                    break;
                }

                var capacity = line.UnitPrice * line.Quantity - result[line.VariantId];

                var extra = Math.Min(remaining, capacity);

                result[line.VariantId] += extra;

                remaining -= extra;
            }

            return result;
        }

        private static (List<int> UserIds, List<int> ProductIds, List<int> CategoryIds, List<int> BrandIds) Fill(Discount discount, SaveDiscountDto dto)
        {
            var code = Normalize(dto.Code)
                ?? throw new ArgumentException("کد تخفیف باید ۳ تا ۳۲ کاراکتر و فقط شامل حروف انگلیسی، عدد، خط تیره یا زیرخط باشد.");

            var type = dto.Type!.Value;

            var value = dto.Value!.Value;

            if (type == DiscountType.Percentage)
            {
                if (value <= 0 || value > 100)
                {
                    throw new ArgumentException("درصد تخفیف باید بیشتر از ۰ و حداکثر ۱۰۰ باشد.");
                }
            }
            else if (value < 1 || value != Math.Floor(value))
            {
                throw new ArgumentException("مبلغ تخفیف باید عدد صحیح و حداقل ۱ باشد.");
            }

            if (dto.MaxDiscountAmount.HasValue && dto.MaxDiscountAmount.Value <= 0)
            {
                throw new ArgumentException("سقف مبلغ تخفیف باید بیشتر از صفر باشد.");
            }

            if (dto.MinItemsTotal.HasValue && dto.MinItemsTotal.Value <= 0)
            {
                throw new ArgumentException("حداقل مبلغ خرید باید بیشتر از صفر باشد.");
            }

            if (dto.StartsAt.HasValue && dto.EndsAt.HasValue && dto.EndsAt.Value <= dto.StartsAt.Value)
            {
                throw new ArgumentException("زمان پایان باید بعد از زمان شروع باشد.");
            }

            var audience = dto.Audience!.Value;

            var scope = dto.ProductScope!.Value;

            var userIds = audience == DiscountAudience.SpecificUsers
                ? (dto.UserIds ?? new List<int>()).Distinct().ToList()
                : new List<int>();

            var productIds = scope == DiscountProductScope.SelectedProducts
                ? (dto.ProductIds ?? new List<int>()).Distinct().ToList()
                : new List<int>();

            var categoryIds = scope == DiscountProductScope.SelectedProducts
                ? (dto.CategoryIds ?? new List<int>()).Distinct().ToList()
                : new List<int>();

            var brandIds = scope == DiscountProductScope.SelectedProducts
                ? (dto.BrandIds ?? new List<int>()).Distinct().ToList()
                : new List<int>();

            if (audience == DiscountAudience.SpecificUsers && userIds.Count == 0)
            {
                throw new ArgumentException("برای کد تخفیف اختصاصی حداقل یک کاربر انتخاب کنید.");
            }

            if (scope == DiscountProductScope.SelectedProducts && productIds.Count == 0 && categoryIds.Count == 0 && brandIds.Count == 0)
            {
                throw new ArgumentException("برای کد تخفیف محدود، حداقل یک محصول، دسته‌بندی یا برند انتخاب کنید.");
            }

            var description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();

            discount.Code = code;
            discount.Description = description;
            discount.Type = type;
            discount.Value = value;
            discount.MaxDiscountAmount = type == DiscountType.Percentage ? dto.MaxDiscountAmount : null;
            discount.MinItemsTotal = dto.MinItemsTotal;
            discount.StartsAt = dto.StartsAt?.UtcDateTime;
            discount.EndsAt = dto.EndsAt?.UtcDateTime;
            discount.TotalUsageLimit = dto.TotalUsageLimit;
            discount.PerUserLimit = dto.PerUserLimit;
            discount.Audience = audience;
            discount.ProductScope = scope;
            discount.IsActive = dto.IsActive;

            return (userIds, productIds, categoryIds, brandIds);
        }

        private async Task ValidateReferencesAsync(List<int> userIds, List<int> productIds, List<int> categoryIds, List<int> brandIds, CancellationToken cancellationToken)
        {
            if (userIds.Count > 0)
            {
                var customerRoleId = await GetCustomerRoleIdAsync(cancellationToken);

                var valid = await _context.Users
                    .AsNoTracking()
                    .Where(u => userIds.Contains(u.Id)
                        && _context.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == customerRoleId)
                        && !_context.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId != customerRoleId))
                    .CountAsync(cancellationToken);

                if (valid != userIds.Count)
                {
                    throw new ArgumentException("یک یا چند کاربر انتخاب‌شده وجود ندارند یا مشتری نیستند.");
                }
            }

            if (productIds.Count > 0)
            {
                var found = await _context.Products.CountAsync(p => productIds.Contains(p.Id), cancellationToken);

                if (found != productIds.Count)
                {
                    throw new ArgumentException("یک یا چند محصول انتخاب‌شده وجود ندارند.");
                }
            }

            if (categoryIds.Count > 0)
            {
                var found = await _context.Categories.CountAsync(c => categoryIds.Contains(c.Id), cancellationToken);

                if (found != categoryIds.Count)
                {
                    throw new ArgumentException("یک یا چند دسته‌بندی انتخاب‌شده وجود ندارند.");
                }
            }

            if (brandIds.Count > 0)
            {
                var found = await _context.Brands.CountAsync(b => brandIds.Contains(b.Id), cancellationToken);

                if (found != brandIds.Count)
                {
                    throw new ArgumentException("یک یا چند برند انتخاب‌شده وجود ندارند.");
                }
            }
        }

        public async Task<DiscountDto> CreateAsync(int adminId, SaveDiscountDto dto, CancellationToken cancellationToken = default)
        {
            var discount = new Discount { CreatedByUserId = adminId, CreatedAt = DateTime.UtcNow };

            var (userIds, productIds, categoryIds, brandIds) = Fill(discount, dto);

            await ValidateReferencesAsync(userIds, productIds, categoryIds, brandIds, cancellationToken);

            if (await _context.Discounts.AnyAsync(d => d.Code == discount.Code, cancellationToken))
            {
                throw new ConflictException(DuplicateMessage);
            }

            discount.Users = userIds.Select(id => new DiscountUser { UserId = id }).ToList();

            discount.Products = productIds.Select(id => new DiscountProduct { ProductId = id }).ToList();

            discount.Categories = categoryIds.Select(id => new DiscountCategory { CategoryId = id }).ToList();

            discount.Brands = brandIds.Select(id => new DiscountBrand { BrandId = id }).ToList();

            _context.Discounts.Add(discount);

            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException exception) when (exception.GetBaseException() is SqlException { Number: 2601 or 2627 })
            {
                throw new ConflictException(DuplicateMessage);
            }

            return await GetByIdAsync(discount.Id, cancellationToken);
        }

        public async Task<DiscountDto> EditAsync(int id, EditDiscountDto dto, CancellationToken cancellationToken = default)
        {
            await using (var transaction = await _context.Database.BeginTransactionAsync(cancellationToken))
            {
                await LockAsync(id, cancellationToken);

                var discount = await _context.Discounts.FirstAsync(d => d.Id == id, cancellationToken);

                RowVersionGuard.EnsureCurrent(discount.RowVersion, dto.RowVersion);

                var oldCode = discount.Code;

                var (userIds, productIds, categoryIds, brandIds) = Fill(discount, dto);

                await ValidateReferencesAsync(userIds, productIds, categoryIds, brandIds, cancellationToken);

                if (discount.Code != oldCode)
                {
                    if (await _context.Orders.AnyAsync(o => o.DiscountId == id, cancellationToken))
                    {
                        throw new ConflictException("کد تخفیفی که قبلاً استفاده شده قابل تغییر نیست. آن را غیرفعال و کد جدیدی ایجاد کنید.");
                    }

                    var code = discount.Code;

                    if (await _context.Discounts.AnyAsync(d => d.Id != id && d.Code == code, cancellationToken))
                    {
                        throw new ConflictException(DuplicateMessage);
                    }
                }

                await _context.DiscountUsers.Where(u => u.DiscountId == id).ExecuteDeleteAsync(cancellationToken);

                await _context.DiscountProducts.Where(p => p.DiscountId == id).ExecuteDeleteAsync(cancellationToken);

                await _context.DiscountCategories.Where(c => c.DiscountId == id).ExecuteDeleteAsync(cancellationToken);

                await _context.DiscountBrands.Where(b => b.DiscountId == id).ExecuteDeleteAsync(cancellationToken);

                _context.DiscountUsers.AddRange(userIds.Select(userId => new DiscountUser { DiscountId = id, UserId = userId }));

                _context.DiscountProducts.AddRange(productIds.Select(productId => new DiscountProduct { DiscountId = id, ProductId = productId }));

                _context.DiscountCategories.AddRange(categoryIds.Select(categoryId => new DiscountCategory { DiscountId = id, CategoryId = categoryId }));

                _context.DiscountBrands.AddRange(brandIds.Select(brandId => new DiscountBrand { DiscountId = id, BrandId = brandId }));

                discount.UpdatedAt = DateTime.UtcNow;

                try
                {
                    await _context.SaveChangesAsync(cancellationToken);
                }
                catch (DbUpdateException exception) when (exception.GetBaseException() is SqlException { Number: 2601 or 2627 })
                {
                    throw new ConflictException(DuplicateMessage);
                }

                await transaction.CommitAsync(cancellationToken);
            }

            return await GetByIdAsync(id, cancellationToken);
        }

        public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            await LockAsync(id, cancellationToken);

            if (await _context.Orders.AnyAsync(o => o.DiscountId == id, cancellationToken))
            {
                throw new ConflictException("کد تخفیفی که استفاده شده قابل حذف نیست. آن را غیرفعال کنید.");
            }

            await _context.Discounts.Where(d => d.Id == id).ExecuteDeleteAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);
        }

        public async Task<PagedResult<DiscountListDto>> GetPagedAsync(int page, int pageSize, string? search, bool? isActive, CancellationToken cancellationToken = default)
        {
            var skip = ShopHelpers.ToSkip(page, pageSize);

            var query = _context.Discounts.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToUpperInvariant();

                query = query.Where(d => d.Code.Contains(term));
            }

            if (isActive.HasValue)
            {
                query = query.Where(d => d.IsActive == isActive.Value);
            }

            var totalCount = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderByDescending(d => d.Id)
                .Skip(skip)
                .Take(pageSize)
                .Select(d => new DiscountListDto
                {
                    Id = d.Id,
                    Code = d.Code,
                    Description = d.Description,
                    Type = d.Type,
                    Value = d.Value,
                    Audience = d.Audience,
                    ProductScope = d.ProductScope,
                    IsActive = d.IsActive,
                    StartsAt = d.StartsAt,
                    EndsAt = d.EndsAt,
                    TotalUsageLimit = d.TotalUsageLimit,
                    CreatedAt = d.CreatedAt,
                    UsedCount = _context.Orders.Count(o => o.DiscountId == d.Id && o.Status != OrderStatus.Cancelled && o.Status != OrderStatus.Expired)
                })
                .ToListAsync(cancellationToken);

            return new PagedResult<DiscountListDto>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        public async Task<PagedResult<CustomerLookupDto>> SearchCustomersAsync(string? search, int page, int pageSize, CancellationToken cancellationToken = default)
        {
            var skip = ShopHelpers.ToSkip(page, pageSize);

            var customerRoleId = await GetCustomerRoleIdAsync(cancellationToken);

            var query = _context.Users
                .AsNoTracking()
                .Where(u => _context.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == customerRoleId)
                    && !_context.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId != customerRoleId));

            var term = search?.Trim();

            if (!string.IsNullOrEmpty(term))
            {
                query = query.Where(u => u.FullName.Contains(term) || (u.PhoneNumber != null && u.PhoneNumber.Contains(term)));
            }

            var totalCount = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderBy(u => u.FullName)
                .ThenBy(u => u.Id)
                .Skip(skip)
                .Take(pageSize)
                .Select(u => new CustomerLookupDto { Id = u.Id, FullName = u.FullName, PhoneNumber = u.PhoneNumber })
                .ToListAsync(cancellationToken);

            return new PagedResult<CustomerLookupDto>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        public async Task<List<DiscountCategoryDto>> SearchCategoriesAsync(string? search, CancellationToken cancellationToken = default)
        {
            var all = await _context.Categories
                .AsNoTracking()
                .Select(c => new { c.Id, c.Name, c.ParentCategoryId })
                .ToListAsync(cancellationToken);

            var byId = all.ToDictionary(c => c.Id);

            string PathOf(int id)
            {
                var names = new List<string>();

                int? current = id;

                var guard = 0;

                while (current.HasValue && byId.TryGetValue(current.Value, out var node) && guard++ < 20)
                {
                    names.Add(node.Name);

                    current = node.ParentCategoryId;
                }

                names.Reverse();

                return string.Join(" › ", names);
            }

            var term = search?.Trim();

            return all
                .Where(c => string.IsNullOrEmpty(term) || c.Name.Contains(term, StringComparison.OrdinalIgnoreCase))
                .Select(c => new DiscountCategoryDto { Id = c.Id, Name = c.Name, ParentId = c.ParentCategoryId, Path = PathOf(c.Id) })
                .OrderBy(c => c.Path)
                .Take(100)
                .ToList();
        }

        public async Task<List<DiscountBrandDto>> SearchBrandsAsync(string? search, CancellationToken cancellationToken = default)
        {
            var query = _context.Brands.AsNoTracking().AsQueryable();

            var term = search?.Trim();

            if (!string.IsNullOrEmpty(term))
            {
                query = query.Where(b => b.Name.Contains(term));
            }

            return await query
                .OrderBy(b => b.Name)
                .Take(100)
                .Select(b => new DiscountBrandDto { Id = b.Id, Name = b.Name })
                .ToListAsync(cancellationToken);
        }

        public async Task<List<DiscountProductDto>> SearchProductsAsync(string? search, CancellationToken cancellationToken = default)
        {
            var query = _context.Products.AsNoTracking().AsQueryable();

            var term = search?.Trim();

            if (!string.IsNullOrEmpty(term))
            {
                query = query.Where(p => p.Name.Contains(term));
            }

            return await query
                .OrderBy(p => p.Name)
                .Take(50)
                .Select(p => new DiscountProductDto { Id = p.Id, Name = p.Name })
                .ToListAsync(cancellationToken);
        }

        public async Task<DiscountDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var result = await _context.Discounts
                .AsNoTracking()
                .Where(d => d.Id == id)
                .Select(d => new DiscountDto
                {
                    Id = d.Id,
                    Code = d.Code,
                    Description = d.Description,
                    Type = d.Type,
                    Value = d.Value,
                    MaxDiscountAmount = d.MaxDiscountAmount,
                    MinItemsTotal = d.MinItemsTotal,
                    Audience = d.Audience,
                    ProductScope = d.ProductScope,
                    IsActive = d.IsActive,
                    StartsAt = d.StartsAt,
                    EndsAt = d.EndsAt,
                    TotalUsageLimit = d.TotalUsageLimit,
                    PerUserLimit = d.PerUserLimit,
                    CreatedByUserId = d.CreatedByUserId,
                    CreatedAt = d.CreatedAt,
                    UpdatedAt = d.UpdatedAt,
                    RowVersion = d.RowVersion,
                    UsedCount = _context.Orders.Count(o => o.DiscountId == d.Id && o.Status != OrderStatus.Cancelled && o.Status != OrderStatus.Expired)
                })
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundException(NotFoundMessage);

            result.Products = await (from dp in _context.DiscountProducts.AsNoTracking()
                                     join p in _context.Products.AsNoTracking() on dp.ProductId equals p.Id
                                     where dp.DiscountId == id
                                     orderby p.Name
                                     select new DiscountProductDto { Id = p.Id, Name = p.Name })
                .ToListAsync(cancellationToken);

            result.Categories = await (from dc in _context.DiscountCategories.AsNoTracking()
                                       join c in _context.Categories.AsNoTracking() on dc.CategoryId equals c.Id
                                       where dc.DiscountId == id
                                       orderby c.Name
                                       select new DiscountProductDto { Id = c.Id, Name = c.Name })
                .ToListAsync(cancellationToken);

            result.Brands = await (from db in _context.DiscountBrands.AsNoTracking()
                                   join b in _context.Brands.AsNoTracking() on db.BrandId equals b.Id
                                   where db.DiscountId == id
                                   orderby b.Name
                                   select new DiscountProductDto { Id = b.Id, Name = b.Name })
                .ToListAsync(cancellationToken);

            result.Users = await (from du in _context.DiscountUsers.AsNoTracking()
                                  join u in _context.Users.AsNoTracking() on du.UserId equals u.Id
                                  where du.DiscountId == id
                                  orderby u.FullName
                                  select new DiscountUserDto { Id = u.Id, FullName = u.FullName, PhoneNumber = u.PhoneNumber })
                .ToListAsync(cancellationToken);

            if (result.CreatedByUserId is int creatorId)
            {
                result.CreatedByName = await _context.Users
                    .AsNoTracking()
                    .Where(u => u.Id == creatorId)
                    .Select(u => u.FullName)
                    .FirstOrDefaultAsync(cancellationToken);
            }

            return result;
        }

        public async Task<PagedResult<DiscountUsageDto>> GetUsagesAsync(int id, int page, int pageSize, CancellationToken cancellationToken = default)
        {
            var skip = ShopHelpers.ToSkip(page, pageSize);

            if (!await _context.Discounts.AnyAsync(d => d.Id == id, cancellationToken))
            {
                throw new NotFoundException(NotFoundMessage);
            }

            var query = _context.Orders.AsNoTracking().Where(o => o.DiscountId == id);

            var totalCount = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderByDescending(o => o.Id)
                .Skip(skip)
                .Take(pageSize)
                .Select(o => new DiscountUsageDto
                {
                    OrderId = o.Id,
                    UserId = o.UserId,
                    Status = o.Status,
                    DiscountAmount = o.DiscountAmount,
                    Total = o.Total,
                    CreatedAt = o.CreatedAt
                })
                .ToListAsync(cancellationToken);

            return new PagedResult<DiscountUsageDto>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }
    }
}
