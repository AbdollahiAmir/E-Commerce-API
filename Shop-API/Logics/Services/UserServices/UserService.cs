using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Shop_API.Constants;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.DTOs.UserDTOs;
using Shop_API.Data;
using Shop_API.Exceptions;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.ProductHelpers;
using Shop_API.Logics.IServices.IAuthServices;
using Shop_API.Logics.IServices.ISecurityServices;
using Shop_API.Logics.IServices.IUserServices;
using Shop_API.Models.SecurityModels;

namespace Shop_API.Logics.Services.UserServices
{
    public class UserService : IUserService
    {
        private const int MaxPageSize = 100;
        private const string InvalidAccessMessage = "دسترسی شما معتبر نیست.";
        private const string SelfMessage = "شما نمی‌توانید حساب یا نقش‌های خودتان را از این بخش تغییر دهید.";
        private const string HigherUserMessage = "شما اجازه‌ی مدیریت کاربری را ندارید که مجوزهای او برابر یا فراتر از مجوزهای شماست.";

        private readonly AppDbContext _context;
        private readonly IUserAccessService _userAccessService;
        private readonly IAuditService _audit;

        public UserService(AppDbContext context, IUserAccessService userAccessService, IAuditService audit)
        {
            _audit = audit;
            _context = context;
            _userAccessService = userAccessService;
        }

        private async Task<UserAccess> GetActorAsync(int actorId, CancellationToken cancellationToken)
        {
            var access = await _userAccessService.GetAsync(actorId, cancellationToken);

            if (access is not { IsActive: true })
            {
                throw new ForbiddenException(InvalidAccessMessage);
            }

            return access;
        }

        private static string ToAsciiDigits(string value)
        {
            return string.Create(value.Length, value, (span, source) =>
            {
                for (var i = 0; i < source.Length; i++)
                {
                    var c = source[i];

                    span[i] = c is >= '۰' and <= '۹'
                        ? (char)('0' + (c - '۰'))
                        : c is >= '٠' and <= '٩'
                            ? (char)('0' + (c - '٠'))
                            : c;
                }
            });
        }

        private async Task SaveAsync(CancellationToken cancellationToken)
        {
            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new ConflictException("این کاربر هم‌زمان توسط عملیات دیگری تغییر کرده است. لطفاً دوباره تلاش کنید.");
            }
            catch (DbUpdateException exception) when (exception.GetBaseException() is SqlException { Number: 2601 or 2627 })
            {
                throw new ConflictException("این نقش قبلاً برای کاربر ثبت شده است. لطفاً دوباره تلاش کنید.");
            }
            catch (DbUpdateException exception) when (exception.GetBaseException() is SqlException { Number: 547 })
            {
                throw new ConflictException("نقش یا کاربر انتخاب‌شده هم‌زمان حذف شد. لطفاً دوباره تلاش کنید.");
            }
        }

        private async Task LockUserAsync(int id, CancellationToken cancellationToken)
        {
            var locked = await _context.Database
                .SqlQuery<int>($"SELECT [Id] AS [Value] FROM [Users] WITH (UPDLOCK, ROWLOCK) WHERE [Id] = {id}")
                .ToListAsync(cancellationToken);

            if (locked.Count == 0)
            {
                throw new NotFoundException("کاربر مورد نظر یافت نشد.");
            }
        }

        private async Task<HashSet<string>> LoadUserPermissionsAsync(int userId, CancellationToken cancellationToken)
        {
            var keys = await (from ur in _context.UserRoles
                              join c in _context.RoleClaims on ur.RoleId equals c.RoleId
                              where ur.UserId == userId && c.ClaimType == Permissions.ClaimType
                              select c.ClaimValue!).Distinct().ToListAsync(cancellationToken);

            return keys.ToHashSet(StringComparer.Ordinal);
        }

        private async Task<Dictionary<int, HashSet<string>>> LoadRolePermissionMapAsync(IEnumerable<int> roleIds, CancellationToken cancellationToken)
        {
            var ids = roleIds.Distinct().ToList();

            var rows = await _context.RoleClaims
                .AsNoTracking()
                .Where(c => ids.Contains(c.RoleId) && c.ClaimType == Permissions.ClaimType)
                .Select(c => new { c.RoleId, Key = c.ClaimValue! })
                .ToListAsync(cancellationToken);

            return rows
                .GroupBy(c => c.RoleId)
                .ToDictionary(g => g.Key, g => g.Select(c => c.Key).ToHashSet(StringComparer.Ordinal));
        }

        private static HashSet<string> UnionOf(IEnumerable<int> roleIds, Dictionary<int, HashSet<string>> map)
        {
            var result = new HashSet<string>(StringComparer.Ordinal);

            foreach (var id in roleIds)
            {
                if (map.TryGetValue(id, out var set))
                {
                    result.UnionWith(set);
                }
            }

            return result;
        }

        private async Task EnsureCanManageAsync(UserAccess actor, int actorId, int targetId, CancellationToken cancellationToken)
        {
            if (targetId == actorId)
            {
                throw new ForbiddenException(SelfMessage);
            }

            var targetPermissions = await LoadUserPermissionsAsync(targetId, cancellationToken);

            if (!Permissions.IsStrictlyAbove(actor.Permissions, targetPermissions))
            {
                throw new ForbiddenException(HigherUserMessage);
            }
        }

        private async Task<UserDto?> LoadUserAsync(UserAccess actor, int actorId, int id, CancellationToken cancellationToken)
        {
            var user = await _context.Users
                .AsNoTracking()
                .Where(u => u.Id == id)
                .Select(u => new UserDto
                {
                    Id = u.Id,
                    RowVersion = u.ConcurrencyStamp ?? RowVersionGuard.UnsetStamp,
                    FullName = u.FullName,
                    PhoneNumber = u.PhoneNumber!,
                    PhoneNumberConfirmed = u.PhoneNumberConfirmed,
                    IsActive = u.IsActive,
                    CreatedAt = u.CreatedAt,
                    UpdatedAt = u.UpdatedAt,
                    Roles = (from ur in _context.UserRoles
                             join r in _context.Roles on ur.RoleId equals r.Id
                             where ur.UserId == u.Id
                             orderby r.Name
                             select new UserRoleDto
                             {
                                 Id = r.Id,
                                 Name = r.Name!,
                                 DisplayName = r.DisplayName
                             }).ToList()
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (user != null)
            {
                user.CanManage = user.Id != actorId
                    && Permissions.IsStrictlyAbove(actor.Permissions, await LoadUserPermissionsAsync(user.Id, cancellationToken));
            }

            return user;
        }

        public async Task<PagedResult<UserListDto>> GetPagedAsync(int actorId, int page, int pageSize, string? search, bool? isActive, int? roleId, CancellationToken cancellationToken = default)
        {
            var actor = await GetActorAsync(actorId, cancellationToken);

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

            var query = _context.Users.AsNoTracking();

            var term = search?.Trim();

            if (!string.IsNullOrEmpty(term))
            {
                var digits = ToAsciiDigits(term);

                query = query.Where(u => u.FullName.Contains(term) || u.PhoneNumber!.StartsWith(digits));
            }

            if (isActive.HasValue)
            {
                query = query.Where(u => u.IsActive == isActive.Value);
            }

            if (roleId.HasValue)
            {
                query = query.Where(u => _context.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == roleId.Value));
            }

            var totalCount = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderByDescending(u => u.CreatedAt)
                .ThenByDescending(u => u.Id)
                .Skip((int)skip)
                .Take(pageSize)
                .Select(u => new UserListDto
                {
                    Id = u.Id,
                    FullName = u.FullName,
                    PhoneNumber = u.PhoneNumber!,
                    IsActive = u.IsActive,
                    CreatedAt = u.CreatedAt,
                    Roles = (from ur in _context.UserRoles
                             join r in _context.Roles on ur.RoleId equals r.Id
                             where ur.UserId == u.Id
                             orderby r.Name
                             select new UserRoleDto
                             {
                                 Id = r.Id,
                                 Name = r.Name!,
                                 DisplayName = r.DisplayName
                             }).ToList()
                })
                .ToListAsync(cancellationToken);

            var map = await LoadRolePermissionMapAsync(items.SelectMany(i => i.Roles.Select(r => r.Id)), cancellationToken);

            foreach (var item in items)
            {
                item.CanManage = item.Id != actorId
                    && Permissions.IsStrictlyAbove(actor.Permissions, UnionOf(item.Roles.Select(r => r.Id), map));
            }

            return new PagedResult<UserListDto>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        public async Task<UserDto?> GetByIdAsync(int actorId, int id, CancellationToken cancellationToken = default)
        {
            var actor = await GetActorAsync(actorId, cancellationToken);

            return await LoadUserAsync(actor, actorId, id, cancellationToken);
        }

        public async Task<UserDto> EditAsync(int actorId, int id, EditUserDto dto, CancellationToken cancellationToken = default)
        {
            var actor = await GetActorAsync(actorId, cancellationToken);

            if (id == actorId)
            {
                throw new ForbiddenException(SelfMessage);
            }

            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            await LockUserAsync(id, cancellationToken);

            await EnsureCanManageAsync(actor, actorId, id, cancellationToken);

            var user = await _context.Users.FirstAsync(u => u.Id == id, cancellationToken);

            RowVersionGuard.EnsureCurrent(user.ConcurrencyStamp, dto.RowVersion);

            var changed = false;

            var deactivated = false;

            var oldName = user.FullName;

            var oldActive = user.IsActive;

            if (dto.FullName != null)
            {
                var fullName = dto.FullName.Trim();

                if (fullName.Length < 2 || fullName.Length > 100)
                {
                    throw new ArgumentException("نام و نام خانوادگی باید بین ۲ تا ۱۰۰ کاراکتر باشد.");
                }

                if (fullName != user.FullName)
                {
                    user.FullName = fullName;

                    changed = true;
                }
            }

            if (dto.IsActive.HasValue && dto.IsActive.Value != user.IsActive)
            {
                user.IsActive = dto.IsActive.Value;

                deactivated = !user.IsActive;

                changed = true;
            }

            if (changed)
            {
                user.UpdatedAt = DateTime.UtcNow;

                user.ConcurrencyStamp = Guid.NewGuid().ToString();

                await SaveAsync(cancellationToken);

                if (deactivated)
                {
                    var now = DateTime.UtcNow;

                    await _context.RefreshTokens
                        .Where(t => t.UserId == id && t.RevokedAt == null)
                        .ExecuteUpdateAsync(setters => setters.SetProperty(t => t.RevokedAt, now), cancellationToken);
                }

                var changes = new List<AuditChange>();

                if (user.FullName != oldName)
                {
                    changes.Add(new AuditChange("نام", oldName, user.FullName));
                }

                if (user.IsActive != oldActive)
                {
                    changes.Add(new AuditChange("وضعیت", oldActive ? "فعال" : "غیرفعال", user.IsActive ? "فعال" : "غیرفعال"));
                }

                var action = user.FullName == oldName && user.IsActive != oldActive
                    ? (user.IsActive ? AuditActions.UserActivate : AuditActions.UserDeactivate)
                    : AuditActions.UserEdit;

                var summary = action switch
                {
                    AuditActions.UserActivate => $"کاربر «{user.FullName}» فعال شد.",
                    AuditActions.UserDeactivate => $"کاربر «{user.FullName}» غیرفعال شد و نشست‌های او ابطال شد.",
                    _ => $"اطلاعات کاربر «{user.FullName}» ویرایش شد."
                };

                await _audit.RecordAsync(AuditTargetType.User, id, user.FullName, action, summary, changes, actorId, cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                _userAccessService.Invalidate(id);
            }

            return (await LoadUserAsync(actor, actorId, id, cancellationToken))!;
        }

        public async Task<UserDto> SetRolesAsync(int actorId, int id, EditUserRolesDto dto, CancellationToken cancellationToken = default)
        {
            var actor = await GetActorAsync(actorId, cancellationToken);

            if (id == actorId)
            {
                throw new ForbiddenException(SelfMessage);
            }

            var roleIds = dto.RoleIds.Distinct().ToList();

            var customerRoleId = await _context.Roles
                .AsNoTracking()
                .Where(r => r.Name == RoleNames.Customer)
                .Select(r => (int?)r.Id)
                .FirstOrDefaultAsync(cancellationToken);

            if (customerRoleId.HasValue && roleIds.Count > 1)
            {
                roleIds.Remove(customerRoleId.Value);
            }

            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            await LockUserAsync(id, cancellationToken);

            await EnsureCanManageAsync(actor, actorId, id, cancellationToken);

            var user = await _context.Users.FirstAsync(u => u.Id == id, cancellationToken);

            RowVersionGuard.EnsureCurrent(user.ConcurrencyStamp, dto.RowVersion);

            var roles = await _context.Roles
                .AsNoTracking()
                .Where(r => roleIds.Contains(r.Id))
                .Select(r => new { r.Id, r.DisplayName })
                .ToListAsync(cancellationToken);

            if (roles.Count != roleIds.Count)
            {
                throw new ArgumentException("یک یا چند نقش انتخاب‌شده وجود ندارد.");
            }

            var permissionMap = await LoadRolePermissionMapAsync(roleIds, cancellationToken);

            var forbidden = roles.FirstOrDefault(r => !Permissions.Covers(actor.Permissions, UnionOf([r.Id], permissionMap)));

            if (forbidden != null)
            {
                throw new ForbiddenException($"شما اجازه‌ی اختصاص نقش «{forbidden.DisplayName}» را ندارید.");
            }

            if (!Permissions.IsStrictlyAbove(actor.Permissions, UnionOf(roleIds, permissionMap)))
            {
                throw new ForbiddenException("مجموع مجوزهای نقش‌های انتخاب‌شده نباید با مجوزهای شما برابر یا بیشتر از آن باشد.");
            }

            var current = await _context.UserRoles
                .Where(ur => ur.UserId == id)
                .Select(ur => ur.RoleId)
                .ToListAsync(cancellationToken);

            var toAdd = roleIds.Except(current).ToList();

            var toRemove = current.Except(roleIds).ToList();

            var changedRoleIds = toAdd.Concat(toRemove).ToList();

            var affectedPermissions = await _context.RoleClaims
                .Where(c => changedRoleIds.Contains(c.RoleId) && c.ClaimType == Permissions.ClaimType)
                .Select(c => c.ClaimValue!)
                .Distinct()
                .ToListAsync(cancellationToken);

            if (affectedPermissions.Any(p => !actor.Permissions.Contains(p)))
            {
                throw new ForbiddenException("شما نمی‌توانید نقشی را اضافه یا حذف کنید که مجوزهایی فراتر از مجوزهای شما دارد.");
            }

            var oldRoleNames = await _context.Roles
                .AsNoTracking()
                .Where(r => current.Contains(r.Id))
                .OrderBy(r => r.DisplayName)
                .Select(r => r.DisplayName)
                .ToListAsync(cancellationToken);

            if (toRemove.Count > 0)
            {
                await _context.UserRoles
                    .Where(ur => ur.UserId == id && toRemove.Contains(ur.RoleId))
                    .ExecuteDeleteAsync(cancellationToken);
            }

            if (toAdd.Count > 0 || toRemove.Count > 0)
            {
                user.UpdatedAt = DateTime.UtcNow;

                user.ConcurrencyStamp = Guid.NewGuid().ToString();

                _context.UserRoles.AddRange(toAdd.Select(roleId => new IdentityUserRole<int>
                {
                    UserId = id,
                    RoleId = roleId
                }));

                await SaveAsync(cancellationToken);

                var newRoleNames = roles.Select(r => r.DisplayName).OrderBy(n => n).ToList();

                await _audit.RecordAsync(
                    AuditTargetType.User,
                    id,
                    user.FullName,
                    AuditActions.UserRoles,
                    $"نقش‌های کاربر «{user.FullName}» تغییر کرد.",
                    [new AuditChange("نقش‌ها", string.Join("، ", oldRoleNames), string.Join("، ", newRoleNames))],
                    actorId,
                    cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);

            _userAccessService.Invalidate(id);

            return (await LoadUserAsync(actor, actorId, id, cancellationToken))!;
        }
    }
}