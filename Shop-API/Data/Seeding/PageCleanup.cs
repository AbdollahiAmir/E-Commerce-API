using Microsoft.EntityFrameworkCore;
using Shop_API.Models.PageModels;

namespace Shop_API.Data.Seeding
{
    public static class PageCleanup
    {
        private static readonly (string Key, string Slug, string Title)[] SystemPages =
        [
            ("home", "home", "صفحه اصلی"),
            ("products", "products", "محصولات"),
            ("blog", "blog", "مقالات")
        ];

        public static async Task RunAsync(IServiceProvider services)
        {
            var context = services.GetRequiredService<AppDbContext>();
            var legacy = await context.Pages.Where(p => p.IsSystem && p.Type != "SYSTEM").ToListAsync();
            foreach (var page in legacy)
            {
                page.Type = "SYSTEM";
                page.SystemKey ??= page.Slug;
                page.Content = null;
                page.ContentJson = null;
                page.IsActive = page.Status == PageStatus.Published;
            }

            foreach (var item in SystemPages)
            {
                var page = await context.Pages.FirstOrDefaultAsync(p => p.SystemKey == item.Key);
                if (page == null)
                {
                    page = new Page
                    {
                        Type = "SYSTEM", SystemKey = item.Key, Slug = item.Slug, Title = item.Title,
                        Content = null, ContentJson = null, IsSystem = true, IsActive = true,
                        Status = PageStatus.Published, CreatedAt = DateTime.UtcNow, PublishedAt = DateTime.UtcNow
                    };
                    context.Pages.Add(page);
                }
                else
                {
                    page.Type = "SYSTEM";
                    page.IsSystem = true;
                    page.Content = null;
                    page.ContentJson = null;
                    page.Status = PageStatus.Published;
                    page.IsActive = true;
                    page.PublishedAt ??= DateTime.UtcNow;
                }
            }

            await context.SaveChangesAsync();
        }
    }
}