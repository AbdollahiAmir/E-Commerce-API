using Microsoft.EntityFrameworkCore;
using Shop_API.Constants;
using Shop_API.Models.PageModels;

namespace Shop_API.Data.Seeding
{
    public static class PageSeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            var context = services.GetRequiredService<AppDbContext>();

            foreach (var definition in SystemPages.All)
            {
                var existing = await context.Pages.FirstOrDefaultAsync(p => p.Slug == definition.Slug);

                if (existing != null)
                {
                    if (!existing.IsSystem)
                    {
                        existing.IsSystem = true;

                        await context.SaveChangesAsync();
                    }

                    continue;
                }

                context.Pages.Add(new Page
                {
                    Slug = definition.Slug,
                    Title = definition.Title,
                    IsSystem = true,
                    Status = PageStatus.Draft,
                    ContentJson = definition.ContentJson(),
                    ShowInFooter = definition.Slug != "home",
                    MenuOrder = definition.Order,
                    CreatedAt = DateTime.UtcNow
                });

                await context.SaveChangesAsync();
            }
        }
    }
}
