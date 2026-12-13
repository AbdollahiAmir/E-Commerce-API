using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Shop_API.Constants;
using System.Threading.RateLimiting;

namespace Shop_API.Extensions;

public static class RateLimitingExtensions
{
    private static string PartitionKey(HttpContext httpContext)
    {
        var userId = httpContext.User.FindFirst("sub")?.Value;

        return userId != null
            ? $"user:{userId}"
            : $"ip:{httpContext.Connection.RemoteIpAddress}";
    }

    private static void AddPerClientPolicy(RateLimiterOptions options, string name, int permitLimit)
    {
        options.AddPolicy(name, httpContext =>
            RateLimitPartition.GetFixedWindowLimiter(
                PartitionKey(httpContext),
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = permitLimit,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                }));
    }

    public static IServiceCollection AddApplicationRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.OnRejected = async (context, cancellationToken) =>
            {
                context.HttpContext.Response.StatusCode =
                    StatusCodes.Status429TooManyRequests;

                await context.HttpContext.Response.WriteAsJsonAsync(
                    new ProblemDetails
                    {
                        Status = StatusCodes.Status429TooManyRequests,
                        Title = "تعداد درخواست بیش از حد",
                        Detail = "تعداد درخواست‌های شما بیش از حد مجاز است. کمی بعد دوباره تلاش کنید."
                    },
                    cancellationToken);
            };

            options.AddPolicy(RateLimitPolicies.Auth, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 20,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    }));

            AddPerClientPolicy(options, RateLimitPolicies.Checkout, 10);
            AddPerClientPolicy(options, RateLimitPolicies.Public, 120);
            AddPerClientPolicy(options, RateLimitPolicies.Comments, 5);
            AddPerClientPolicy(options, RateLimitPolicies.Returns, 5);
            AddPerClientPolicy(options, RateLimitPolicies.Uploads, 30);

            options.AddPolicy(RateLimitPolicies.Contact, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 5,
                        Window = TimeSpan.FromMinutes(10),
                        QueueLimit = 0
                    }));
        });

        return services;
    }
}