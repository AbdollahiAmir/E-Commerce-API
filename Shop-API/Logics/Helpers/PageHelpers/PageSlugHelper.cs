using Shop_API.Constants;
using Shop_API.Exceptions;
using Shop_API.Logics.Helpers.CommonHelpers;

namespace Shop_API.Logics.Helpers.PageHelpers
{
    public static class PageSlugHelper
    {
        public const int MaxLength = 100;

        public const int MinLength = 2;

        public static string Normalize(string? input)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                return string.Empty;
            }

            var withoutHalfSpace = input.Replace("\u200c", string.Empty).Replace("\u200f", string.Empty).Replace("\u200e", string.Empty);

            return SlugHelper.ToSlug(withoutHalfSpace, MaxLength);
        }

        public static string RequireValid(string? input)
        {
            var slug = Normalize(input);

            if (slug.Length < MinLength)
            {
                throw new ArgumentException($"نشانی (Slug) باید حداقل {MinLength} نویسه و فقط شامل حروف فارسی یا لاتین، عدد و خط‌تیره باشد.");
            }

            if (ReservedSlugs.IsReserved(slug))
            {
                throw new ArgumentException("این نشانی (Slug) رزرو شده است و قابل استفاده نیست.");
            }

            return slug;
        }

        public static string EnsureNotTaken(string slug, bool taken)
        {
            if (taken)
            {
                throw new ConflictException("این نشانی (Slug) قبلاً برای صفحه‌ی دیگری استفاده شده است.");
            }

            return slug;
        }
    }
}
