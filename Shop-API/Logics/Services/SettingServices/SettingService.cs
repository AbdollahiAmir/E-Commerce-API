using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Shop_API.Constants;
using Shop_API.Data;
using Shop_API.DTOs.SettingDTOs;
using Shop_API.Exceptions;
using Shop_API.Logics.IServices.ISettingServices;
using Shop_API.Models.SettingModels;
using System.Globalization;

namespace Shop_API.Logics.Services.SettingServices
{
    public class SettingService : ISettingService
    {
        private readonly AppDbContext _context;

        public SettingService(AppDbContext context)
        {
            _context = context;
        }

        private static SettingDefinition Find(string key)
        {
            return SettingKeys.All.FirstOrDefault(d => d.Key == key)
                ?? throw new NotFoundException("تنظیم مورد نظر یافت نشد.");
        }

        private static int Parse(SettingDefinition definition, string? stored)
        {
            return int.TryParse(stored, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
                && value >= definition.Min && value <= definition.Max
                    ? value
                    : definition.DefaultValue;
        }

        private static SettingDto Map(SettingDefinition definition, AppSetting? setting)
        {
            return new SettingDto
            {
                Key = definition.Key,
                DisplayName = definition.DisplayName,
                Group = definition.Group,
                Value = Parse(definition, setting?.Value),
                DefaultValue = definition.DefaultValue,
                Min = definition.Min,
                Max = definition.Max,
                UpdatedAt = setting?.UpdatedAt
            };
        }

        public async Task<int> GetValueAsync(string key, CancellationToken cancellationToken = default)
        {
            var definition = Find(key);

            var stored = await _context.AppSettings
                .AsNoTracking()
                .Where(s => s.Key == definition.Key)
                .Select(s => s.Value)
                .FirstOrDefaultAsync(cancellationToken);

            return Parse(definition, stored);
        }

        public async Task<IReadOnlyList<SettingDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            var stored = await _context.AppSettings.AsNoTracking().ToListAsync(cancellationToken);

            return SettingKeys.All
                .Select(d => Map(d, stored.FirstOrDefault(s => s.Key == d.Key)))
                .ToList();
        }

        public async Task<SettingDto> EditAsync(string key, int value, int adminId, CancellationToken cancellationToken = default)
        {
            var definition = Find(key);

            if (value < definition.Min || value > definition.Max)
            {
                throw new ArgumentException($"مقدار «{definition.DisplayName}» باید بین {definition.Min} تا {definition.Max} باشد.");
            }

            var setting = await _context.AppSettings.FirstOrDefaultAsync(s => s.Key == definition.Key, cancellationToken);

            if (setting == null)
            {
                setting = new AppSetting { Key = definition.Key };

                _context.AppSettings.Add(setting);
            }

            setting.Value = value.ToString(CultureInfo.InvariantCulture);
            setting.UpdatedByUserId = adminId;
            setting.UpdatedAt = DateTime.UtcNow;

            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException exception) when (exception.GetBaseException() is SqlException { Number: 2601 or 2627 })
            {
                throw new ConflictException("این تنظیم هم‌زمان تغییر کرده است. لطفاً دوباره تلاش کنید.");
            }

            return Map(definition, setting);
        }
    }
}