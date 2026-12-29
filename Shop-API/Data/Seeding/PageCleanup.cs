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
            foreach (var item in SystemPages)
            {
                var page = await context.Pages.FirstOrDefaultAsync(p => p.SystemKey == item.Key || p.Slug == item.Slug);
                if (page == null)
                {
                    page = new Page
                    {
                        Type = "SYSTEM", SystemKey = item.Key, Slug = item.Slug, Title = item.Title,
                        Content = null, IsActive = true, CreatedAt = DateTime.UtcNow
                    };
                    context.Pages.Add(page);
                }
                else
                {
                    page.Type = "SYSTEM";
                    page.SystemKey = item.Key;
                    page.Content = null;
                }
            }
            await context.SaveChangesAsync();
        }
    }
}