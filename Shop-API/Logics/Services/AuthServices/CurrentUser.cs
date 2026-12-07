using Shop_API.Constants;
using Shop_API.Exceptions;
using Shop_API.Logics.IServices.IAuthServices;

namespace Shop_API.Logics.Services.AuthServices
{
    public class CurrentUser : ICurrentUser
    {
        private readonly IHttpContextAccessor _accessor;
        private readonly IUserAccessService _access;

        public CurrentUser(IHttpContextAccessor accessor, IUserAccessService access)
        {
            _accessor = accessor;
            _access = access;
        }

        public int? UserId => int.TryParse(_accessor.HttpContext?.User.FindFirst("sub")?.Value, out var id) ? id : null;

        public async Task<bool> HasPermissionAsync(string permission, CancellationToken cancellationToken = default)
        {
            var value = _accessor.HttpContext?.User.FindFirst("sub")?.Value;

            if (!int.TryParse(value, out var userId))
            {
                return false;
            }

            var access = await _access.GetAsync(userId, cancellationToken);

            return access is { IsActive: true } && Permissions.IsSatisfied(access.Permissions, permission);
        }

        public async Task EnsureCanActivateAsync(CancellationToken cancellationToken = default)
        {
            if (!await HasPermissionAsync(Permissions.Products.Activate, cancellationToken))
            {
                throw new ForbiddenException("برای فعال یا غیرفعال کردن به مجوز «فعال و غیرفعال کردن محصول» نیاز دارید.");
            }
        }
    }
}
