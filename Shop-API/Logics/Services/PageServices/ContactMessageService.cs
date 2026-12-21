using Microsoft.EntityFrameworkCore;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.DTOs.PageDTOs;
using Shop_API.Data;
using Shop_API.Exceptions;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.ProductHelpers;
using Shop_API.Logics.IServices.IPageServices;
using Shop_API.Models.PageModels;
using System.Net.Mail;

namespace Shop_API.Logics.Services.PageServices
{
    public class ContactMessageService : IContactMessageService
    {
        private const string NotFoundMessage = "پیام مورد نظر یافت نشد.";

        private readonly AppDbContext _context;

        public ContactMessageService(AppDbContext context)
        {
            _context = context;
        }

        private static string? Clean(string? value, int max, string field, bool multiline = false)
        {
            var text = value?.Trim();

            if (string.IsNullOrEmpty(text))
            {
                return null;
            }

            if (text.Any(c => char.IsControl(c) && !(multiline && (c == '\n' || c == '\r'))))
            {
                throw new ArgumentException($"فیلد «{field}» شامل نویسه‌ی غیرمجاز است.");
            }

            if (text.Length > max)
            {
                throw new ArgumentException($"فیلد «{field}» نباید بیشتر از {max} نویسه باشد.");
            }

            return text;
        }

        public async Task SubmitAsync(SubmitContactMessageDto dto, string? ipAddress, string? userAgent, CancellationToken cancellationToken = default)
        {
            var name = Clean(dto.Name, 100, "نام") ?? throw new ArgumentException("نام الزامی است.");

            var message = Clean(dto.Message, 2000, "متن پیام", true) ?? throw new ArgumentException("متن پیام الزامی است.");

            if (message.Length < 10)
            {
                throw new ArgumentException("متن پیام باید حداقل ۱۰ نویسه باشد.");
            }

            string? phone = null;

            var phoneInput = Clean(dto.PhoneNumber, 20, "شماره تماس");

            if (phoneInput != null)
            {
                if (!PhoneNumberHelper.TryNormalize(phoneInput, out var normalized))
                {
                    throw new ArgumentException("شماره موبایل معتبر نیست.");
                }

                phone = normalized;
            }

            var email = Clean(dto.Email, 150, "ایمیل");

            if (email != null)
            {
                try
                {
                    var parsed = new MailAddress(email);

                    if (parsed.Address != email || !parsed.Host.Contains('.'))
                    {
                        throw new FormatException();
                    }
                }
                catch (FormatException)
                {
                    throw new ArgumentException("ایمیل معتبر نیست.");
                }
            }

            if (phone == null && email == null)
            {
                throw new ArgumentException("حداقل یکی از راه‌های تماس (شماره موبایل یا ایمیل) را وارد کنید.");
            }

            _context.ContactMessages.Add(new ContactMessage
            {
                Name = name,
                PhoneNumber = phone,
                Email = email,
                Subject = Clean(dto.Subject, 150, "موضوع"),
                Message = message,
                IpAddress = ipAddress,
                UserAgent = userAgent?.Length > 300 ? userAgent[..300] : userAgent,
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync(cancellationToken);
        }

        private static ContactMessageDto ToDto(ContactMessage m, string? readByName) => new()
        {
            Id = m.Id,
            Name = m.Name,
            PhoneNumber = m.PhoneNumber,
            Email = m.Email,
            Subject = m.Subject,
            Message = m.Message,
            IpAddress = m.IpAddress,
            CreatedAt = m.CreatedAt,
            IsRead = m.IsRead,
            ReadAt = m.ReadAt,
            ReadByName = readByName
        };

        public async Task<PagedResult<ContactMessageDto>> GetPagedAsync(int page, int pageSize, bool? isRead, string? search, CancellationToken cancellationToken = default)
        {
            var skip = ShopHelpers.ToSkip(page, pageSize);

            var query = _context.ContactMessages.AsNoTracking().AsQueryable();

            if (isRead.HasValue)
            {
                query = query.Where(m => m.IsRead == isRead.Value);
            }

            var term = search?.Trim();

            if (!string.IsNullOrEmpty(term))
            {
                query = query.Where(m => m.Name.Contains(term) || m.Message.Contains(term)
                    || (m.Subject != null && m.Subject.Contains(term))
                    || (m.Email != null && m.Email.Contains(term))
                    || (m.PhoneNumber != null && m.PhoneNumber.Contains(term)));
            }

            var totalCount = await query.CountAsync(cancellationToken);

            var rows = await query
                .OrderByDescending(m => m.CreatedAt)
                .ThenByDescending(m => m.Id)
                .Skip(skip)
                .Take(pageSize)
                .Select(m => new
                {
                    Message = m,
                    ReadByName = _context.Users.Where(u => u.Id == m.ReadByUserId).Select(u => u.FullName).FirstOrDefault()
                })
                .ToListAsync(cancellationToken);

            return new PagedResult<ContactMessageDto>
            {
                Items = rows.Select(r => ToDto(r.Message, r.ReadByName)).ToList(),
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        public async Task<ContactMessageDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var row = await _context.ContactMessages
                .AsNoTracking()
                .Where(m => m.Id == id)
                .Select(m => new
                {
                    Message = m,
                    ReadByName = _context.Users.Where(u => u.Id == m.ReadByUserId).Select(u => u.FullName).FirstOrDefault()
                })
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundException(NotFoundMessage);

            return ToDto(row.Message, row.ReadByName);
        }

        public async Task<ContactMessageDto> SetReadAsync(int actorId, int id, bool isRead, CancellationToken cancellationToken = default)
        {
            var message = await _context.ContactMessages.FirstOrDefaultAsync(m => m.Id == id, cancellationToken)
                ?? throw new NotFoundException(NotFoundMessage);

            message.IsRead = isRead;
            message.ReadAt = isRead ? DateTime.UtcNow : null;
            message.ReadByUserId = isRead ? actorId : null;

            await _context.SaveChangesAsync(cancellationToken);

            return await GetByIdAsync(id, cancellationToken);
        }

        public Task<int> GetUnreadCountAsync(CancellationToken cancellationToken = default)
        {
            return _context.ContactMessages.CountAsync(m => !m.IsRead, cancellationToken);
        }

        public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            var removed = await _context.ContactMessages.Where(m => m.Id == id).ExecuteDeleteAsync(cancellationToken);

            if (removed == 0)
            {
                throw new NotFoundException(NotFoundMessage);
            }
        }
    }
}
