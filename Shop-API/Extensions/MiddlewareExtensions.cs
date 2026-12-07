using Scalar.AspNetCore;

namespace Shop_API.Extensions;

public static class MiddlewareExtensions
{
    public static WebApplication UseApplicationPipeline(this WebApplication app)
    {
        app.UseExceptionHandler();
        app.UseStatusCodePages();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi().AllowAnonymous();
            app.MapScalarApiReference().AllowAnonymous();
        }

        app.UseHttpsRedirection();

        app.UseAuthentication();

        app.UseRateLimiter();

        app.UseAuthorization();

        app.MapControllers();

        return app;
    }
}