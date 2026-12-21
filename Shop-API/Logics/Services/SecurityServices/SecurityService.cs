using Microsoft.EntityFrameworkCore;
using Shop_API.Constants;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.DTOs.SecurityDTOs;
using Shop_API.Data;
using Shop_API.Exceptions;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.ProductHelpers;
using Shop_API.Logics.IServices.IAuthServices;
using Shop_API.Logics.IServices.ISecurityServices;
using Shop_API.Models.SecurityModels;
using System.Text.Json;

namespace Shop_API.Logics.Services.SecurityServices
{
    public class SecurityService : ISecurityService
    {
        private const string InvalidAccessMessage = "دسترسی شما معتبر نیست.";
        private const string HigherUserMessage = "شما اجازه‌ی مدیریت نشست‌های کاربری را ندارید که مجوزهای او برابر یا فراتر از مجوزهای شماست.";

        private static readonly IReadOnlyDictionary<LoginOutcome, string> OutcomeNames = new Dictionary<LoginOutcome, string>
        {
            [LoginOutcome.Success] = "ورود موفق",
            [LoginOutcome.InvalidPassword] = "رمز عبور اشتباه",
            [LoginOutcome.UnknownUser] = "شماره‌ی ثبت‌نشده",
            [LoginOutcome.Locked] = "حساب قفل‌شده",
            [LoginOutcome.Inactive] = "حساب غیرفعال"
        };

        private readonly AppDbContext _context;
        private readonly IUserAccessService _access;
        private readonly IAuditService _audit;

        public SecurityService(AppDbContext context, IUserAccessService access, IAuditService audit)
        {
            _context = context;
            _access = access;
            _audit = audit;
        }

        private static List<AuditChangeDto> ReadChanges(string? stored)
        {
            if (string.IsNullOrEmpty(stored))
            {
                return [];
            }

            try
            {
                return JsonSerializer.Deserialize<List<AuditChangeDto>>(stored, new JsonSerializerOptions(JsonSerializerDefaults.Web)) ?? [];
            }
            catch (JsonException)
            {
                return [];
            }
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

        public IReadOnlyList<AuditActionDto> GetAuditActions()
        {
            return AuditActions.DisplayNames
                .Select(a => new AuditActionDto { Key = a.Key, DisplayName = a.Value })
                .ToList();
        }

        public async Task<PagedResult<AuditLogDto>> GetAuditLogsAsync(int page, int pageSize, string? targetType, int? targetId, int? actorId, string? action, string? search, DateTime? from, DateTime? to, CancellationToken cancellationToken = default)
        {
            var skip = ShopHelpers.ToSkip(page, pageSize);

            var query = _context.AuditLogs.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(targetType))
            {
                var type = targetType.Trim().ToLowerInvariant() switch
                {
                    "user" => AuditTargetType.User,
                    "role" => AuditTargetType.Role,
                    _ => throw new ArgumentException("نوع هدف باید user یا role باشد.")
                };

                query = query.Where(a => a.TargetType == type);
            }

            if (targetId.HasValue)
            {
                query = query.Where(a => a.TargetId == targetId.Value);
            }

            if (actorId.HasValue)
            {
                query = query.Where(a => a.ActorUserId == actorId.Value);
            }

            if (!string.IsNullOrWhiteSpace(action))
            {
                var key = action.Trim();

                query = query.Where(a => a.Action == key);
            }

            var term = search?.Trim();

            if (!string.IsNullOrEmpty(term))
            {
                query = query.Where(a => a.Summary.Contains(term) || (a.TargetName != null && a.TargetName.Contains(term)) || (a.ActorName != null && a.ActorName.Contains(term)));
            }

            if (from.HasValue)
            {
                var start = from.Value.ToUniversalTime();

                query = query.Where(a => a.OccurredAt >= start);
            }

            if (to.HasValue)
            {
                var end = to.Value.ToUniversalTime();

                query = query.Where(a => a.OccurredAt <= end);
            }

            var totalCount = await query.CountAsync(cancellationToken);

            var rows = await query
                .OrderByDescending(a => a.OccurredAt)
                .ThenByDescending(a => a.Id)
                .Skip(skip)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            var items = rows.Select(a => new AuditLogDto
            {
                Id = a.Id,
                OccurredAt = a.OccurredAt,
                ActorUserId = a.ActorUserId,
                ActorName = a.ActorName,
                TargetType = a.TargetType == AuditTargetType.User ? "user" : "role",
                TargetId = a.TargetId,
                TargetName = a.TargetName,
                Action = a.Action,
                ActionDisplay = AuditActions.DisplayNames.TryGetValue(a.Action, out var display) ? display : a.Action,
                Summary = a.Summary,
                Changes = ReadChanges(a.Changes),
                IpAddress = a.IpAddress
            }).ToList();

            return new PagedResult<AuditLogDto>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        public async Task<PagedResult<LoginAttemptDto>> GetLoginAttemptsAsync(int page, int pageSize, int? userId, string? phone, string? outcome, string? ip, DateTime? from, DateTime? to, CancellationToken cancellationToken = default)
        {
            var skip = ShopHelpers.ToSkip(page, pageSize);

            var query = _context.LoginAttempts.AsNoTracking().AsQueryable();

            if (userId.HasValue)
            {
                query = query.Where(a => a.UserId == userId.Value);
            }

            var phoneTerm = phone?.Trim();

            if (!string.IsNullOrEmpty(phoneTerm))
            {
                if (PhoneNumberHelper.TryNormalize(phoneTerm, out var normalized))
                {
                    query = query.Where(a => a.PhoneNumber == normalized);
                }
                else
                {
                    var digits = ToAsciiDigits(phoneTerm);

                    query = query.Where(a => a.PhoneNumber.Contains(digits));
                }
            }

            if (!string.IsNullOrWhiteSpace(outcome))
            {
                if (!Enum.TryParse<LoginOutcome>(outcome.Trim(), true, out var parsed) || !Enum.IsDefined(parsed))
                {
                    throw new ArgumentException("نتیجه‌ی ورود معتبر نیست. مقادیر مجاز: success، invalidPassword، unknownUser، locked، inactive");
                }

                query = query.Where(a => a.Outcome == parsed);
            }

            var ipTerm = ip?.Trim();

            if (!string.IsNullOrEmpty(ipTerm))
            {
                query = query.Where(a => a.IpAddress == ipTerm);
            }

            if (from.HasValue)
            {
                var start = from.Value.ToUniversalTime();

                query = query.Where(a => a.OccurredAt >= start);
            }

            if (to.HasValue)
            {
                var end = to.Value.ToUniversalTime();

                query = query.Where(a => a.OccurredAt <= end);
            }

            var totalCount = await query.CountAsync(cancellationToken);

            var rows = await query
                .OrderByDescending(a => a.OccurredAt)
                .ThenByDescending(a => a.Id)
                .Skip(skip)
                .Take(pageSize)
                .Select(a => new
                {
                    a.Id,
                    a.OccurredAt,
                    a.UserId,
                    UserName = _context.Users.Where(u => u.Id == a.UserId).Select(u => u.FullName).FirstOrDefault(),
                    a.PhoneNumber,
                    a.Outcome,
                    a.IpAddress,
                    a.UserAgent
                })
                .ToListAsync(cancellationToken);

            var items = rows.Select(r => new LoginAttemptDto
            {
                Id = r.Id,
                OccurredAt = r.OccurredAt,
                UserId = r.UserId,
                UserName = r.UserName,
                PhoneNumber = r.PhoneNumber,
                Outcome = r.Outcome.ToString(),
                OutcomeDisplay = OutcomeNames[r.Outcome],
                IsSuccess = r.Outcome == LoginOutcome.Success,
                IpAddress = r.IpAddress,
                UserAgent = r.UserAgent,
                Device = ClientInfoHelper.Describe(r.UserAgent)
            }).ToList();

            return new PagedResult<LoginAttemptDto>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        public async Task<PagedResult<ActiveSessionDto>> GetSessionsAsync(int page, int pageSize, int? userId, string? search, Guid? currentSessionId, CancellationToken cancellationToken = default)
        {
            var skip = ShopHelpers.ToSkip(page, pageSize);

            var now = DateTime.UtcNow;

            var query = _context.RefreshTokens
                .AsNoTracking()
                .Where(t => t.RevokedAt == null && t.ExpiresAt > now);

            if (userId.HasValue)
            {
                query = query.Where(t => t.UserId == userId.Value);
            }

            var term = search?.Trim();

            if (!string.IsNullOrEmpty(term))
            {
                var digits = ToAsciiDigits(term);

                query = query.Where(t => t.User.FullName.Contains(term) || (t.User.PhoneNumber != null && t.User.PhoneNumber.Contains(digits)));
            }

            var totalCount = await query.CountAsync(cancellationToken);

            var rows = await query
                .OrderByDescending(t => t.CreatedAt)
                .ThenByDescending(t => t.Id)
                .Skip(skip)
                .Take(pageSize)
                .Select(t => new
                {
                    t.SessionId,
                    t.UserId,
                    UserName = t.User.FullName,
                    t.User.PhoneNumber,
                    StartedAt = _context.RefreshTokens.Where(x => x.SessionId == t.SessionId).Min(x => x.CreatedAt),
                    LastActiveAt = t.CreatedAt,
                    t.ExpiresAt,
                    t.IpAddress,
                    t.UserAgent
                })
                .ToListAsync(cancellationToken);

            var items = rows.Select(r => new ActiveSessionDto
            {
                SessionId = r.SessionId,
                UserId = r.UserId,
                UserName = r.UserName,
                PhoneNumber = r.PhoneNumber,
                StartedAt = r.StartedAt,
                LastActiveAt = r.LastActiveAt,
                ExpiresAt = r.ExpiresAt,
                IpAddress = r.IpAddress,
                UserAgent = r.UserAgent,
                Device = ClientInfoHelper.Describe(r.UserAgent),
                IsCurrent = currentSessionId.HasValue && currentSessionId.Value == r.SessionId
            }).ToList();

            return new PagedResult<ActiveSessionDto>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        private async Task EnsureCanManageSessionsAsync(int actorId, int targetUserId, CancellationToken cancellationToken)
        {
            if (actorId == targetUserId)
            {
                return;
            }

            var actor = await _access.GetAsync(actorId, cancellationToken);

            if (actor is not { IsActive: true })
            {
                throw new ForbiddenException(InvalidAccessMessage);
            }

            var keys = await (from ur in _context.UserRoles
                              join c in _context.RoleClaims on ur.RoleId equals c.RoleId
                              where ur.UserId == targetUserId && c.ClaimType == Permissions.ClaimType
                              select c.ClaimValue!).Distinct().ToListAsync(cancellationToken);

            if (!Permissions.IsStrictlyAbove(actor.Permissions, keys.ToHashSet(StringComparer.Ordinal)))
            {
                throw new ForbiddenException(HigherUserMessage);
            }
        }

        public async Task RevokeSessionAsync(int actorId, Guid sessionId, CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;

            var target = await _context.RefreshTokens
                .AsNoTracking()
                .Where(t => t.SessionId == sessionId && t.RevokedAt == null && t.ExpiresAt > now)
                .Select(t => new { t.UserId, UserName = t.User.FullName, t.IpAddress, t.UserAgent })
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundException("نشست فعالی با این شناسه یافت نشد.");

            await EnsureCanManageSessionsAsync(actorId, target.UserId, cancellationToken);

            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            var revoked = await _context.RefreshTokens
                .Where(t => t.SessionId == sessionId && t.RevokedAt == null)
                .ExecuteUpdateAsync(setters => setters.SetProperty(t => t.RevokedAt, now), cancellationToken);

            if (revoked == 0)
            {
                throw new NotFoundException("نشست فعالی با این شناسه یافت نشد.");
            }

            await _audit.RecordAsync(
                AuditTargetType.User,
                target.UserId,
                target.UserName,
                AuditActions.SessionRevoke,
                $"نشست کاربر «{target.UserName}» ابطال شد.",
                [new AuditChange("دستگاه", ClientInfoHelper.Describe(target.UserAgent), null), new AuditChange("نشانی IP", target.IpAddress, null)],
                actorId,
                cancellationToken);

            await transaction.CommitAsync(cancellationToken);
        }

        public async Task<RevokeSessionsResultDto> RevokeUserSessionsAsync(int actorId, int userId, CancellationToken cancellationToken = default)
        {
            var user = await _context.Users
                .AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => new { u.FullName })
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundException("کاربر مورد نظر یافت نشد.");

            await EnsureCanManageSessionsAsync(actorId, userId, cancellationToken);

            var now = DateTime.UtcNow;

            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            var sessionCount = await _context.RefreshTokens
                .Where(t => t.UserId == userId && t.RevokedAt == null && t.ExpiresAt > now)
                .Select(t => t.SessionId)
                .Distinct()
                .CountAsync(cancellationToken);

            await _context.RefreshTokens
                .Where(t => t.UserId == userId && t.RevokedAt == null)
                .ExecuteUpdateAsync(setters => setters.SetProperty(t => t.RevokedAt, now), cancellationToken);

            if (sessionCount > 0)
            {
                await _audit.RecordAsync(
                    AuditTargetType.User,
                    userId,
                    user.FullName,
                    AuditActions.SessionRevokeAll,
                    $"همه‌ی نشست‌های کاربر «{user.FullName}» ({sessionCount} نشست) ابطال شد.",
                    null,
                    actorId,
                    cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);

            return new RevokeSessionsResultDto { RevokedSessions = sessionCount };
        }
    }
}
