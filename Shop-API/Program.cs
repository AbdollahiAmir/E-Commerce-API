
using Scalar.AspNetCore;
using Shop_API.Data.Seeding;
using Shop_API.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Register Application Services
builder.Services.AddApplicationServices(
    builder.Configuration,
    builder.Environment);

var app = builder.Build();

// Database Seeding
await using (var scope = app.Services.CreateAsyncScope())
{
    await IdentitySeeder.SeedAsync(scope.ServiceProvider);
}

// Middleware Pipeline
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.MapScalarApiReference().AllowAnonymous();
}

app.UseHttpsRedirection();

app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
