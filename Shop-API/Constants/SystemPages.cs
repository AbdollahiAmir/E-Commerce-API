using Shop_API.DTOs.PageDTOs;
using Shop_API.Logics.Helpers;
using System.Text.Json;

namespace Shop_API.Constants
{
    public sealed record SystemPageDefinition(string Slug, string Title, int Order, Func<PageDocument> BuildContent)
    {
        public string ContentJson() => JsonSerializer.Serialize(BuildContent(), PageContentProcessor.Options);
    }

    public static class SystemPages
    {
        public static readonly IReadOnlyList<SystemPageDefinition> All =
        [
            new("home", "صفحه اصلی", 0, () => new PageDocument()),
            new("products", "محصولات", 10, () => new PageDocument()),
            new("blog", "بلاگ", 20, () => new PageDocument())
        ];

        public static readonly IReadOnlyList<string> Released = ["about", "contact"];
    }
}
