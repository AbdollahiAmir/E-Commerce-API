using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Shop_API.Constants;
using Shop_API.DTOs.AuthDTOs;
using Shop_API.Data;
using Shop_API.Exceptions;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.ProductHelpers;
using Shop_API.Logics.IServices.IAuthServices;
using Shop_API.Logics.IServices.ISecurityServices;
using Shop_API.Models.AuthModels;
using Shop_API.Models.SecurityModels;
using System.Globalization;

namespace Shop_API.Logics.Services.AuthServices
{
    public class AuthService : IAuthService
    {
        private const string InvalidCredentialsMessage = "شماره موبایل یا رمز عبور اشتباه است.";
        private const string InvalidSessionMessage = "نشست شما معتبر نیست. لطفاً دوباره وارد شوید.";
        private const string InactiveMessage = "حساب کاربری شما غیرفعال شده است.";
        private const string InvalidPhoneMessage = "شماره موبایل معتبر نیست.";
        private const string DuplicatePhoneMessage = "این شماره موبایل قبلاً ثبت شده است.";
        private const int RefreshReuseGraceSeconds = 10;

        private static readonly ApplicationUser DummyUser = new();
        private static readonly string DummyHash = new PasswordHasher<ApplicationUser>().HashPassword(DummyUser, "Dummy-Password-1");

        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ITokenService _tokenService;
        private readonly LockoutOptions _lockout;
        private readonly IUserAccessService _access;
        private readonly IAuditService _audit;
        private readonly IHttpContextAccessor _accessor;

        public AuthService(AppDbContext context, UserManager<ApplicationUser> userManager, ITokenService tokenService, IOptions<IdentityOptions> identityOptions, IUserAccessService access, IAuditService audit, IHttpContextAccessor accessor)
        {
            _audit = audit;
            _accessor = accessor;
            _access = access;
            _lockout = identityOptions.Value.Lockout;
            _context = context;
            _userManager = userManager;
            _tokenService = tokenService;
        }

        private (RefreshToken Entity, AuthResponseDto Response) BuildSession(int userId, Guid sessionId)
        {
            var access = _tokenService.CreateAccessToken(userId, sessionId);

            var refresh = _tokenService.CreateRefreshToken();

            var entity = new RefreshToken
            {
                UserId = userId,
                SessionId = sessionId,
                TokenHash = refresh.Hash,
                ExpiresAt = refresh.ExpiresAt,
                IpAddress = ClientInfoHelper.Ip(_accessor.HttpContext),
                UserAgent = ClientInfoHelper.UserAgent(_accessor.HttpContext)
            };

            var response = new AuthResponseDto
            {
                AccessToken = access.Token,
                AccessTokenExpiresAt = access.ExpiresAt,
                RefreshToken = refresh.Token,
                RefreshTokenExpiresAt = refresh.ExpiresAt
            };

            return (entity, response);
        }

        private static void ThrowIdentityErrors(IdentityResult result)
        {
            if (result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.DuplicateUserName)))
            {
                throw new ConflictException(DuplicatePhoneMessage);
            }

            throw new ArgumentException(string.Join(" ", result.Errors.Select(e => e.Description)));
        }

        private static void EnsureNotLocked(ApplicationUser user)
        {
            var now = DateTimeOffset.UtcNow;

            if (user.LockoutEnabled && user.LockoutEnd.HasValue && user.LockoutEnd.Value > now)
            {
                var minutes = (int)Math.Ceiling((user.LockoutEnd.Value - now).TotalMinutes);

                throw new LockedException($"به‌دلیل تلاش‌های ناموفق زیاد، حساب شما موقتاً قفل شده است. {minutes} دقیقه‌ی دیگر دوباره تلاش کنید.");
            }
        }

        private Task<int> RevokeAllSessionsAsync(int userId, CancellationToken cancellationToken)
        {
            var now = DateTime.UtcNow;

            return _context.RefreshTokens
                .Where(t => t.UserId == userId && t.RevokedAt == null)
                .ExecuteUpdateAsync(setters => setters.SetProperty(t => t.RevokedAt, now), cancellationToken);
        }

        private async Task RegisterFailedAttemptAsync(int userId)
        {
            await _context.Users
                .Where(u => u.Id == userId && u.LockoutEnabled)
                .ExecuteUpdateAsync(setters => setters.SetProperty(u => u.AccessFailedCount, u => u.AccessFailedCount + 1), CancellationToken.None);

            var maxAttempts = _lockout.MaxFailedAccessAttempts;

            DateTimeOffset? lockoutEnd = DateTimeOffset.UtcNow.Add(_lockout.DefaultLockoutTimeSpan);

            await _context.Users
                .Where(u => u.Id == userId && u.LockoutEnabled && u.AccessFailedCount >= maxAttempts)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(u => u.LockoutEnd, lockoutEnd)
                    .SetProperty(u => u.AccessFailedCount, 0), CancellationToken.None);
        }

        public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto, CancellationToken cancellationToken = default)
        {
            if (!PhoneNumberHelper.TryNormalize(dto.PhoneNumber, out var phone))
            {
                throw new ArgumentException(InvalidPhoneMessage);
            }

            var fullName = dto.FullName.Trim();

            if (fullName.Length < 2)
            {
                throw new ArgumentException("نام و نام خانوادگی باید حداقل ۲ کاراکتر باشد.");
            }

            var user = new ApplicationUser
            {
                UserName = phone,
                PhoneNumber = phone,
                FullName = fullName
            };

            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            IdentityResult result;

            try
            {
                result = await _userManager.CreateAsync(user, dto.Password);

                if (result.Succeeded)
                {
                    result = await _userManager.AddToRoleAsync(user, RoleNames.Customer);
                }
            }
            catch (DbUpdateException exception) when (exception.GetBaseException() is SqlException { Number: 2601 or 2627 })
            {
                throw new ConflictException(DuplicatePhoneMessage);
            }

            if (!result.Succeeded)
            {
                ThrowIdentityErrors(result);
            }

            var (entity, response) = BuildSession(user.Id, Guid.NewGuid());

            _context.RefreshTokens.Add(entity);

            _audit.StageLoginAttempt(user.Id, phone, LoginOutcome.Success, entity.SessionId);

            await _context.SaveChangesAsync(cancellationToken);

            await _audit.RecordAsync(AuditTargetType.User, user.Id, user.FullName, AuditActions.UserRegister, $"کاربر «{user.FullName}» ثبت‌نام کرد.", null, user.Id, cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return response;
        }

        public async Task<AuthResponseDto> LoginAsync(LoginDto dto, CancellationToken cancellationToken = default)
        {
            if (!PhoneNumberHelper.TryNormalize(dto.PhoneNumber, out var phone))
            {
                throw new ArgumentException(InvalidPhoneMessage);
            }

            var user = await _userManager.FindByNameAsync(phone);

            if (user == null)
            {
                _userManager.PasswordHasher.VerifyHashedPassword(DummyUser, DummyHash, dto.Password);

                await _audit.RecordLoginAttemptAsync(null, phone, LoginOutcome.UnknownUser);

                throw new UnauthorizedException(InvalidCredentialsMessage);
            }

            try
            {
                EnsureNotLocked(user);
            }
            catch (LockedException)
            {
                await _audit.RecordLoginAttemptAsync(user.Id, phone, LoginOutcome.Locked);

                throw;
            }

            var passwordValid = await _userManager.CheckPasswordAsync(user, dto.Password);

            if (!passwordValid)
            {
                await RegisterFailedAttemptAsync(user.Id);

                await _audit.RecordLoginAttemptAsync(user.Id, phone, LoginOutcome.InvalidPassword);

                throw new UnauthorizedException(InvalidCredentialsMessage);
            }

            if (!user.IsActive)
            {
                await _audit.RecordLoginAttemptAsync(user.Id, phone, LoginOutcome.Inactive);

                throw new ForbiddenException(InactiveMessage);
            }

            if (user.AccessFailedCount > 0)
            {
                await _userManager.ResetAccessFailedCountAsync(user);
            }

            var (entity, response) = BuildSession(user.Id, Guid.NewGuid());

            _context.RefreshTokens.Add(entity);

            _audit.StageLoginAttempt(user.Id, phone, LoginOutcome.Success, entity.SessionId);

            await _context.SaveChangesAsync(cancellationToken);

            return response;
        }

        public async Task<AuthResponseDto> RefreshAsync(RefreshTokenRequestDto dto, CancellationToken cancellationToken = default)
        {
            var hash = _tokenService.HashRefreshToken(dto.RefreshToken);

            var now = DateTime.UtcNow;

            var stored = await _context.RefreshTokens
                .AsNoTracking()
                .Where(t => t.TokenHash == hash)
                .Select(t => new
                {
                    t.Id,
                    t.UserId,
                    t.SessionId,
                    t.ReplacedByTokenId,
                    t.ExpiresAt,
                    t.RevokedAt,
                    t.User.IsActive
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (stored == null)
            {
                throw new UnauthorizedException(InvalidSessionMessage);
            }

            if (stored.RevokedAt.HasValue)
            {
                if (stored.ReplacedByTokenId.HasValue && stored.RevokedAt.Value < now.AddSeconds(-RefreshReuseGraceSeconds))
                {
                    await RevokeAllSessionsAsync(stored.UserId, cancellationToken);
                }

                throw new UnauthorizedException(InvalidSessionMessage);
            }

            if (stored.ExpiresAt <= now)
            {
                throw new UnauthorizedException(InvalidSessionMessage);
            }

            if (!stored.IsActive)
            {
                throw new ForbiddenException(InactiveMessage);
            }

            var (entity, response) = BuildSession(stored.UserId, stored.SessionId == Guid.Empty ? Guid.NewGuid() : stored.SessionId);

            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            _context.RefreshTokens.Add(entity);

            await _context.SaveChangesAsync(cancellationToken);

            var revoked = await _context.RefreshTokens
                .Where(t => t.Id == stored.Id && t.RevokedAt == null)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(t => t.RevokedAt, now)
                    .SetProperty(t => t.ReplacedByTokenId, entity.Id), cancellationToken);

            if (revoked == 0)
            {
                throw new UnauthorizedException(InvalidSessionMessage);
            }

            await transaction.CommitAsync(cancellationToken);

            return response;
        }

        public async Task LogoutAsync(RefreshTokenRequestDto dto, CancellationToken cancellationToken = default)
        {
            var hash = _tokenService.HashRefreshToken(dto.RefreshToken);

            var now = DateTime.UtcNow;

            var stored = await _context.RefreshTokens
                .AsNoTracking()
                .Where(t => t.TokenHash == hash)
                .Select(t => new { t.Id, t.SessionId })
                .FirstOrDefaultAsync(cancellationToken);

            if (stored == null)
            {
                return;
            }

            var tokens = stored.SessionId == Guid.Empty
                ? _context.RefreshTokens.Where(t => t.Id == stored.Id)
                : _context.RefreshTokens.Where(t => t.SessionId == stored.SessionId);

            await tokens
                .Where(t => t.RevokedAt == null)
                .ExecuteUpdateAsync(setters => setters.SetProperty(t => t.RevokedAt, now), cancellationToken);
        }

        public async Task LogoutAllAsync(int userId, CancellationToken cancellationToken = default)
        {
            await RevokeAllSessionsAsync(userId, cancellationToken);
        }

        public async Task<MeDto> GetMeAsync(int userId, CancellationToken cancellationToken = default)
        {
            var me = await _context.Users
                .AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => new
                {
                    Dto = new MeDto
                    {
                        Id = u.Id,
                        FullName = u.FullName,
                        PhoneNumber = u.PhoneNumber!,
                        CreatedAt = u.CreatedAt,
                        Roles = (from ur in _context.UserRoles
                                 join r in _context.Roles on ur.RoleId equals r.Id
                                 where ur.UserId == u.Id
                                 select r.Name!).ToList()
                    },
                    u.IsActive
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (me == null)
            {
                throw new UnauthorizedException(InvalidSessionMessage);
            }

            if (!me.IsActive)
            {
                throw new ForbiddenException(InactiveMessage);
            }

            var access = await _access.GetAsync(userId, cancellationToken);

            if (access != null)
            {
                me.Dto.IsAdmin = access.IsAdmin;

                me.Dto.Permissions = Permissions.All
                    .Select(p => p.Key)
                    .Where(key => Permissions.IsSatisfied(access.Permissions, key))
                    .ToList();
            }

            return me.Dto;
        }

        public async Task<MeDto> EditMeAsync(int userId, EditMeDto dto, CancellationToken cancellationToken = default)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
                ?? throw new UnauthorizedException(InvalidSessionMessage);

            if (!user.IsActive)
            {
                throw new ForbiddenException(InactiveMessage);
            }

            if (dto.FullName != null)
            {
                var fullName = dto.FullName.Trim();

                if (fullName.Length < 2 || fullName.Length > 100)
                {
                    throw new ArgumentException("نام و نام خانوادگی باید بین ۲ تا ۱۰۰ کاراکتر باشد.");
                }

                if (fullName != user.FullName)
                {
                    var oldName = user.FullName;

                    user.FullName = fullName;

                    user.UpdatedAt = DateTime.UtcNow;

                    user.ConcurrencyStamp = Guid.NewGuid().ToString();

                    try
                    {
                        await _context.SaveChangesAsync(cancellationToken);
                    }
                    catch (DbUpdateConcurrencyException)
                    {
                        throw new ConflictException("اطلاعات شما هم‌زمان توسط عملیات دیگری تغییر کرده است. لطفاً دوباره تلاش کنید.");
                    }

                    await _audit.RecordAsync(AuditTargetType.User, userId, user.FullName, AuditActions.UserProfile, $"کاربر «{user.FullName}» پروفایل خود را ویرایش کرد.", [new AuditChange("نام", oldName, user.FullName)], userId, cancellationToken);
                }
            }

            return await GetMeAsync(userId, cancellationToken);
        }

        public async Task<AuthResponseDto> ChangePasswordAsync(int userId, ChangePasswordDto dto, CancellationToken cancellationToken = default)
        {
            if (dto.CurrentPassword == dto.NewPassword)
            {
                throw new ArgumentException("رمز عبور جدید باید با رمز عبور فعلی متفاوت باشد.");
            }

            var user = await _userManager.FindByIdAsync(userId.ToString(CultureInfo.InvariantCulture))
                ?? throw new UnauthorizedException(InvalidSessionMessage);

            if (!user.IsActive)
            {
                throw new ForbiddenException(InactiveMessage);
            }

            EnsureNotLocked(user);

            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            var result = await _userManager.ChangePasswordAsync(user, dto.CurrentPassword, dto.NewPassword);

            if (!result.Succeeded)
            {
                if (result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.PasswordMismatch)))
                {
                    await RegisterFailedAttemptAsync(user.Id);

                    await transaction.CommitAsync(cancellationToken);

                    throw new ArgumentException("رمز عبور فعلی اشتباه است.");
                }

                throw new ArgumentException(string.Join(" ", result.Errors.Select(e => e.Description)));
            }

            if (user.AccessFailedCount > 0)
            {
                await _userManager.ResetAccessFailedCountAsync(user);
            }

            await RevokeAllSessionsAsync(userId, cancellationToken);

            var (entity, response) = BuildSession(userId, Guid.NewGuid());

            _context.RefreshTokens.Add(entity);

            await _context.SaveChangesAsync(cancellationToken);

            await _audit.RecordAsync(AuditTargetType.User, userId, user.FullName, AuditActions.UserPassword, $"کاربر «{user.FullName}» رمز عبور خود را تغییر داد و نشست‌های قبلی او ابطال شد.", null, userId, cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return response;
        }
    }
}