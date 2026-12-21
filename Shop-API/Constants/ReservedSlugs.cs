using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.PageHelpers;
using Shop_API.Logics.Helpers.ProductHelpers;

namespace Shop_API.Constants
{
    public static class ReservedSlugs
    {
        public static readonly IReadOnlyList<string> All =
        [
            "home", "products", "product", "category", "categories", "brand", "brands", "blog", "cart", "checkout",
            "login", "logout", "register", "auth", "admin", "dashboard", "account", "profile", "orders", "order",
            "payment", "payments", "downloads", "addresses", "api", "media", "files", "search", "store", "assets",
            "static", "sitemap", "sitemap.xml", "robots.txt", "favicon.ico", "404", "error"
        ];

        private static readonly HashSet<string> Normalized = All
            .Select(s => PageSlugHelper.Normalize(s))
            .Concat(All)
            .ToHashSet(StringComparer.Ordinal);

        public static bool IsReserved(string slug) => Normalized.Contains(slug);
    }
}
