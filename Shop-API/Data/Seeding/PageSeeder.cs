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

            var released = await context.Pages.Where(p => p.IsSystem && SystemPages.Released.Contains(p.Slug)).ToListAsync();

            foreach (var page in released)
            {
                page.IsSystem = false;
            }

            if (released.Count > 0)
            {
                await context.SaveChangesAsync();
            }

            foreach (var definition in SystemPages.All)
            {
                var existing = await context.Pages.FirstOrDefaultAsync(p => p.Slug == definition.Slug);

                if (existing != null)
                {
                    var changed = false;

                    if (!existing.IsSystem)
                    {
                        existing.IsSystem = true;
                        changed = true;
                    }

                    if (existing.UpdatedAt == null && existing.ContentJson != definition.ContentJson())
                    {
                        existing.ContentJson = definition.ContentJson();
                        changed = true;
                    }

                    if (existing.Status != PageStatus.Published)
                    {
                        existing.Status = PageStatus.Published;
                        existing.PublishedAt ??= DateTime.UtcNow;
                        changed = true;
                    }

                    if (changed)
                    {
                        await context.SaveChangesAsync();
                    }

                    continue;
                }

                context.Pages.Add(new Page
                {
                    Slug = definition.Slug,
                    Title = definition.Title,
                    IsSystem = true,
                    Status = PageStatus.Published,
                    PublishedAt = DateTime.UtcNow,
                    ContentJson = definition.ContentJson(),
                    ShowInFooter = false,
                    MenuOrder = definition.Order,
                    CreatedAt = DateTime.UtcNow
                });

                await context.SaveChangesAsync();
            }
        }
    }
}
