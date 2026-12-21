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
    public class AddressService : IAddressService
    {
        private const int MaxAddressesPerUser = 10;
        private const string NotFoundMessage = "نشانی مورد نظر یافت نشد.";

        private readonly AppDbContext _context;

        public AddressService(AppDbContext context)
        {
            _context = context;
        }

        private IQueryable<AddressDto> Project(IQueryable<Address> query)
        {
            return query.Select(a => new AddressDto
            {
                Id = a.Id,
                ProvinceId = a.City.ProvinceId,
                ProvinceName = a.City.Province.Name,
                CityId = a.CityId,
                CityName = a.City.Name,
                ShippingCost = a.City.ShippingCost,
                IsDeliverable = a.City.IsActive && a.City.Province.IsActive,
                ReceiverName = a.ReceiverName,
                ReceiverPhone = a.ReceiverPhone,
                PostalCode = a.PostalCode,
                Line = a.Line,
                RowVersion = a.RowVersion
            });
        }

        private async Task EnsureCityAvailableAsync(int cityId, CancellationToken cancellationToken)
        {
            if (!await _context.Cities.AnyAsync(c => c.Id == cityId && c.IsActive && c.Province.IsActive, cancellationToken))
            {
                throw new ArgumentException("شهر انتخاب‌شده در دسترس نیست.");
            }
        }

        private static void Apply(Address address, CreateAddressDto dto)
        {
            if (!PhoneNumberHelper.TryNormalize(dto.ReceiverPhone, out var phone))
            {
                throw new ArgumentException("شماره موبایل گیرنده معتبر نیست.");
            }

            var name = dto.ReceiverName.Trim();

            var line = dto.Line.Trim();

            if (name.Length < 2 || line.Length < 5)
            {
                throw new ArgumentException("نام گیرنده یا نشانی کوتاه است.");
            }

            address.CityId = dto.CityId;
            address.ReceiverName = name;
            address.ReceiverPhone = phone;
            address.PostalCode = dto.PostalCode;
            address.Line = line;
        }

        public async Task<IReadOnlyList<AddressDto>> GetAllAsync(int userId, CancellationToken cancellationToken = default)
        {
            return await Project(_context.Addresses.AsNoTracking().Where(a => a.UserId == userId).OrderByDescending(a => a.Id))
                .ToListAsync(cancellationToken);
        }

        public async Task<AddressDto> GetByIdAsync(int userId, int id, CancellationToken cancellationToken = default)
        {
            return await Project(_context.Addresses.AsNoTracking().Where(a => a.Id == id && a.UserId == userId))
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundException(NotFoundMessage);
        }

        public async Task<AddressDto> CreateAsync(int userId, CreateAddressDto dto, CancellationToken cancellationToken = default)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            await _context.LockUserRowAsync(userId, cancellationToken);

            if (await _context.Addresses.CountAsync(a => a.UserId == userId, cancellationToken) >= MaxAddressesPerUser)
            {
                throw new ConflictException($"حداکثر {MaxAddressesPerUser} نشانی می‌توانید ثبت کنید.");
            }

            await EnsureCityAvailableAsync(dto.CityId, cancellationToken);

            var address = new Address { UserId = userId, CreatedAt = DateTime.UtcNow };

            Apply(address, dto);

            _context.Addresses.Add(address);

            await _context.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return await GetByIdAsync(userId, address.Id, cancellationToken);
        }

        public async Task<AddressDto> EditAsync(int userId, int id, EditAddressDto dto, CancellationToken cancellationToken = default)
        {
            var address = await _context.Addresses.FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId, cancellationToken)
                ?? throw new NotFoundException(NotFoundMessage);

            RowVersionGuard.EnsureCurrent(address.RowVersion, dto.RowVersion);

            await EnsureCityAvailableAsync(dto.CityId, cancellationToken);

            Apply(address, dto);

            address.UpdatedAt = DateTime.UtcNow;

            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new ConflictException("این نشانی هم‌زمان تغییر کرده است. لطفاً دوباره تلاش کنید.");
            }

            return await GetByIdAsync(userId, id, cancellationToken);
        }

        public async Task DeleteAsync(int userId, int id, CancellationToken cancellationToken = default)
        {
            var deleted = await _context.Addresses
                .Where(a => a.Id == id && a.UserId == userId)
                .ExecuteDeleteAsync(cancellationToken);

            if (deleted == 0)
            {
                throw new NotFoundException(NotFoundMessage);
            }
        }
    }
}
