using Microsoft.EntityFrameworkCore;

namespace Shop_API.Data.Seeding
{
    public static class PageCleanup
    {
        public static async Task RunAsync(IServiceProvider services)
        {
            var context = services.GetRequiredService<AppDbContext>();

            var flagged = await context.Pages.Where(p => p.IsSystem).ToListAsync();

            if (flagged.Count == 0)
            {
                return;
            }

            foreach (var page in flagged)
            {
                if (page.UpdatedAt == null)
                {
                    context.Pages.Remove(page);
                }
                else
                {
                    page.IsSystem = false;
                }
            }

            await context.SaveChangesAsync();
        }
    }
}
