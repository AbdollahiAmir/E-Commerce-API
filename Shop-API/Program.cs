using Shop_API.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplicationServices(builder.Configuration, builder.Environment);

var app = builder.Build();

await app.SeedDatabaseAsync();

app.UseApplicationPipeline();

app.Run();