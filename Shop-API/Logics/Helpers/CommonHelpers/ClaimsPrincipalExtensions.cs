using Shop_API.Exceptions;
using System.Security.Claims;

namespace Shop_API.Logics.Helpers.CommonHelpers
{
    public static class ClaimsPrincipalExtensions
    {
        public static int GetUserId(this ClaimsPrincipal principal)
        {
            var value = principal.FindFirst("sub")?.Value;

            if (!int.TryParse(value, out var id))
            {
                throw new UnauthorizedException("توکن نامعتبر است.");
            }

            return id;
        }
    }
}