using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Shop_API.DTOs.ShippingDTOs;
using Shop_API.Data;
using Shop_API.Exceptions;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.ProductHelpers;
using Shop_API.Logics.IServices.IShippingServices;
using Shop_API.Models.ShippingModels;

namespace Shop_API.Logics.Services.ShippingServices
{
    public class LocationService : ILocationService
    {
        private const string ProvinceNotFound = "استان مورد نظر یافت نشد.";
        private const string CityNotFound = "شهر مورد نظر یافت نشد.";

        private readonly AppDbContext _context;

        public LocationService(AppDbContext context)
        {
            _context = context;
        }

        private async Task SaveAsync(string inUseMessage, CancellationToken cancellationToken)
        {
            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new ConflictException("این مورد هم‌زمان تغییر کرده است. لطفاً دوباره تلاش کنید.");
            }
            catch (DbUpdateException exception) when (exception.GetBaseException() is SqlException { Number: 2601 or 2627 })
            {
                throw new ConflictException("موردی با این نام قبلاً ثبت شده است.");
            }
            catch (DbUpdateException exception) when (exception.GetBaseException() is SqlException { Number: 547 })
            {
                throw new ConflictException(inUseMessage);
            }
        }

        private static string RequireName(string? name)
        {
            var value = name?.Trim() ?? string.Empty;

            if (value.Length == 0)
            {
                throw new ArgumentException("نام نمی‌تواند خالی باشد.");
            }

            return value;
        }

        private static ProvinceDto Map(Province province)
        {
            return new ProvinceDto
            {
                Id = province.Id,
                Name = province.Name,
                IsActive = province.IsActive,
                RowVersion = province.RowVersion
            };
        }

        private static CityDto Map(City city)
        {
            return new CityDto
            {
                Id = city.Id,
                ProvinceId = city.ProvinceId,
                ProvinceName = city.Province.Name,
                Name = city.Name,
                ShippingCost = city.ShippingCost,
                IsActive = city.IsActive,
                RowVersion = city.RowVersion
            };
        }

        public async Task<IReadOnlyList<ProvinceDto>> GetProvincesAsync(bool onlyActive, CancellationToken cancellationToken = default)
        {
            var provinces = await _context.Provinces
                .AsNoTracking()
                .Where(p => !onlyActive || p.IsActive)
                .OrderBy(p => p.Name)
                .ToListAsync(cancellationToken);

            return provinces.Select(Map).ToList();
        }

        public async Task<IReadOnlyList<CityDto>> GetCitiesAsync(int provinceId, bool onlyActive, CancellationToken cancellationToken = default)
        {
            var exists = await _context.Provinces.AnyAsync(p => p.Id == provinceId && (!onlyActive || p.IsActive), cancellationToken);

            if (!exists)
            {
                throw new NotFoundException(ProvinceNotFound);
            }

            var cities = await _context.Cities
                .AsNoTracking()
                .Include(c => c.Province)
                .Where(c => c.ProvinceId == provinceId && (!onlyActive || c.IsActive))
                .OrderBy(c => c.Name)
                .ToListAsync(cancellationToken);

            return cities.Select(Map).ToList();
        }

        public async Task<ProvinceDto> CreateProvinceAsync(CreateProvinceDto dto, CancellationToken cancellationToken = default)
        {
            var province = new Province { Name = RequireName(dto.Name), IsActive = dto.IsActive };

            _context.Provinces.Add(province);

            await SaveAsync(ProvinceNotFound, cancellationToken);

            return Map(province);
        }

        public async Task<ProvinceDto> EditProvinceAsync(int id, EditProvinceDto dto, CancellationToken cancellationToken = default)
        {
            var province = await _context.Provinces.FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
                ?? throw new NotFoundException(ProvinceNotFound);

            RowVersionGuard.EnsureCurrent(province.RowVersion, dto.RowVersion);

            if (dto.Name != null)
            {
                province.Name = RequireName(dto.Name);
            }

            province.IsActive = dto.IsActive ?? province.IsActive;

            await SaveAsync(ProvinceNotFound, cancellationToken);

            return Map(province);
        }

        public async Task DeleteProvinceAsync(int id, CancellationToken cancellationToken = default)
        {
            const string inUse = "این استان دارای شهر است و قابل حذف نیست.";

            var province = await _context.Provinces.FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
                ?? throw new NotFoundException(ProvinceNotFound);

            if (await _context.Cities.AnyAsync(c => c.ProvinceId == id, cancellationToken))
            {
                throw new ConflictException(inUse);
            }

            _context.Provinces.Remove(province);

            await SaveAsync(inUse, cancellationToken);
        }

        public async Task<CityDto> CreateCityAsync(CreateCityDto dto, CancellationToken cancellationToken = default)
        {
            var province = await _context.Provinces.FirstOrDefaultAsync(p => p.Id == dto.ProvinceId, cancellationToken)
                ?? throw new ArgumentException(ProvinceNotFound);

            var city = new City
            {
                Province = province,
                Name = RequireName(dto.Name),
                ShippingCost = dto.ShippingCost!.Value,
                IsActive = dto.IsActive
            };

            _context.Cities.Add(city);

            await SaveAsync(ProvinceNotFound, cancellationToken);

            return Map(city);
        }

        public async Task<CityDto> EditCityAsync(int id, EditCityDto dto, CancellationToken cancellationToken = default)
        {
            var city = await _context.Cities.Include(c => c.Province).FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
                ?? throw new NotFoundException(CityNotFound);

            RowVersionGuard.EnsureCurrent(city.RowVersion, dto.RowVersion);

            if (dto.Name != null)
            {
                city.Name = RequireName(dto.Name);
            }

            city.ShippingCost = dto.ShippingCost ?? city.ShippingCost;

            city.IsActive = dto.IsActive ?? city.IsActive;

            await SaveAsync(CityNotFound, cancellationToken);

            return Map(city);
        }

        public async Task DeleteCityAsync(int id, CancellationToken cancellationToken = default)
        {
            const string inUse = "برای این شهر نشانی ثبت شده و قابل حذف نیست. می‌توانید آن را غیرفعال کنید.";

            var city = await _context.Cities.FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
                ?? throw new NotFoundException(CityNotFound);

            if (await _context.Addresses.AnyAsync(a => a.CityId == id, cancellationToken))
            {
                throw new ConflictException(inUse);
            }

            _context.Cities.Remove(city);

            await SaveAsync(inUse, cancellationToken);
        }
    }
}
