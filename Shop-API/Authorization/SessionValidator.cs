using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Shop_API.Data;

namespace Shop_API.Authorization
{
    public static class SessionValidator
    {
        public static async Task ValidateAsync(TokenValidatedContext context)
        {
            if (!int.TryParse(context.Principal?.FindFirst("sub")?.Value, out var userId)
                || !Guid.TryParse(context.Principal?.FindFirst("sid")?.Value, out var sessionId)
                || sessionId == Guid.Empty)
            {
                context.Fail("Invalid token.");

                return;
            }

            var database = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();

            var now = DateTime.UtcNow;

            var alive = await database.RefreshTokens
                .AsNoTracking()
                .AnyAsync(t => t.SessionId == sessionId && t.UserId == userId && t.RevokedAt == null && t.ExpiresAt > now && t.User.IsActive, context.HttpContext.RequestAborted);

            if (!alive)
            {
                context.Fail("Session has ended.");
            }
        }
    }
}
