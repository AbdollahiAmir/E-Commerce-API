using Microsoft.EntityFrameworkCore;
using Shop_API.Constants;
using Shop_API.Data;
using Shop_API.DTOs.DashboardDTOs;
using Shop_API.Exceptions;
using Shop_API.Logics.IServices.IAuthServices;
using Shop_API.Logics.IServices.IDashboardServices;
using Shop_API.Logics.IServices.ISettingServices;
using Shop_API.Models.DashboardModels;

namespace Shop_API.Logics.Services.DashboardServices
{
    public class DashboardShortcutService : IDashboardShortcutService
    {
        private readonly AppDbContext _context;
        private readonly IUserAccessService _access;
        private readonly ISettingService _settings;

        public DashboardShortcutService(AppDbContext context, IUserAccessService access, ISettingService settings)
        {
            _context = context;
            _access = access;
            _settings = settings;
        }

        private static ShortcutDto ToDto(ShortcutInfo info) => new()
        {
            Key = info.Key,
            Title = info.Title,
            Group = info.Group,
            Kind = info.Kind == ShortcutKind.Report ? "report" : "menu"
        };

        private async Task<Func<ShortcutInfo, bool>> BuildFilterAsync(int userId, CancellationToken cancellationToken)
        {
            var access = await _access.GetAsync(userId, cancellationToken);

            if (access is not { IsActive: true })
            {
                throw new ForbiddenException("دسترسی شما معتبر نیست.");
            }

            return info => access.IsAdmin || Permissions.IsSatisfied(access.Permissions, info.Permission);
        }

        public async Task<List<ShortcutDto>> GetCatalogAsync(int userId, CancellationToken cancellationToken = default)
        {
            var allowed = await BuildFilterAsync(userId, cancellationToken);

            return DashboardShortcuts.All.Where(allowed).Select(ToDto).ToList();
        }

        public async Task<ShortcutSelectionDto> GetAsync(int userId, CancellationToken cancellationToken = default)
        {
            var allowed = await BuildFilterAsync(userId, cancellationToken);

            var max = await _settings.GetValueAsync(SettingKeys.DashboardMaxShortcuts, cancellationToken);

            var keys = await _context.DashboardShortcuts
                .AsNoTracking()
                .Where(s => s.UserId == userId)
                .OrderBy(s => s.SortOrder)
                .Select(s => s.ShortcutKey)
                .ToListAsync(cancellationToken);

            var items = keys
                .Where(DashboardShortcuts.ByKey.ContainsKey)
                .Select(k => DashboardShortcuts.ByKey[k])
                .Where(allowed)
                .Take(max)
                .Select(ToDto)
                .ToList();

            return new ShortcutSelectionDto { MaxShortcuts = max, Items = items };
        }

        public async Task<ShortcutSelectionDto> SaveAsync(int userId, IReadOnlyList<string> keys, CancellationToken cancellationToken = default)
        {
            var allowed = await BuildFilterAsync(userId, cancellationToken);

            var max = await _settings.GetValueAsync(SettingKeys.DashboardMaxShortcuts, cancellationToken);

            var distinct = keys
                .Select(k => k?.Trim() ?? string.Empty)
                .Distinct(StringComparer.Ordinal)
                .ToList();

            if (distinct.Count > max)
            {
                throw new ArgumentException($"حداکثر {max} میانبر می‌توانید انتخاب کنید.");
            }

            foreach (var key in distinct)
            {
                if (!DashboardShortcuts.ByKey.TryGetValue(key, out var info))
                {
                    throw new ArgumentException($"میانبر «{key}» معتبر نیست.");
                }

                if (!allowed(info))
                {
                    throw new ArgumentException($"به «{info.Title}» دسترسی ندارید.");
                }
            }

            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            await _context.DashboardShortcuts.Where(s => s.UserId == userId).ExecuteDeleteAsync(cancellationToken);

            _context.DashboardShortcuts.AddRange(distinct.Select((key, index) => new DashboardShortcut
            {
                UserId = userId,
                ShortcutKey = key,
                SortOrder = index
            }));

            await _context.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return await GetAsync(userId, cancellationToken);
        }
    }
}
