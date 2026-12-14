using Microsoft.EntityFrameworkCore;
using Shop_API.Data;
using Shop_API.Data.Seeding;

namespace Shop_API.Extensions;

public static class DatabaseExtensions
{
    public static IServiceCollection AddDatabase(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("DefaultConnection")));

        services.AddMemoryCache();

        return services;
    }

    public static async Task SeedDatabaseAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();

        await IdentitySeeder.SeedAsync(scope.ServiceProvider);

        await PageSeeder.SeedAsync(scope.ServiceProvider);
    }
}