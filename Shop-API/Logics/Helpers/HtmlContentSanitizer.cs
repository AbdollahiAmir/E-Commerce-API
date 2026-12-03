using System.Text.RegularExpressions;
using Ganss.Xss;

namespace Shop_API.Logics.Helpers
{
    public static class HtmlContentSanitizer
    {
        private static readonly string[] Tags =
        [
            "p", "br", "hr", "h1", "h2", "h3", "h4", "h5", "h6", "strong", "b", "em", "i", "u", "s", "sub", "sup",
            "blockquote", "ul", "ol", "li", "a", "img", "figure", "figcaption", "table", "thead", "tbody", "tfoot",
            "tr", "th", "td", "pre", "code", "span", "div"
        ];

        private static readonly string[] Attributes = ["href", "src", "alt", "title", "colspan", "rowspan", "dir", "lang", "data-blog-product"];

        private static readonly string[] Schemes = ["http", "https", "mailto", "tel", "media"];

        private static readonly Regex ImageTag = new(@"<img\b[^>]*>", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex MediaSource = new(@"\bsrc=""media:([0-9a-fA-F\-]{36})""", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex ProductAttribute = new(@"\bdata-blog-product=""([^""]*)""", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex AltText = new(@"\balt=""([^""]*)""", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex BlockEnd = new(@"<(br|/p|/div|/li|/h[1-6]|/tr|/td|/th|/blockquote|/figcaption)\b[^>]*>", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public static string Clean(string? html)
        {
            var sanitizer = new HtmlSanitizer();

            sanitizer.AllowedTags.Clear();
            sanitizer.AllowedAttributes.Clear();
            sanitizer.AllowedSchemes.Clear();
            sanitizer.AllowedCssProperties.Clear();
            sanitizer.AllowedAtRules.Clear();
            sanitizer.AllowedClasses.Clear();

            foreach (var tag in Tags)
            {
                sanitizer.AllowedTags.Add(tag);
            }

            foreach (var attribute in Attributes)
            {
                sanitizer.AllowedAttributes.Add(attribute);
            }

            foreach (var scheme in Schemes)
            {
                sanitizer.AllowedSchemes.Add(scheme);
            }

            var clean = sanitizer.Sanitize(html ?? string.Empty).Trim();

            foreach (Match tag in ImageTag.Matches(clean))
            {
                if (!MediaSource.IsMatch(tag.Value))
                {
                    throw new ArgumentException("تصاویر داخل متن باید از کتابخانه‌ی مدیا انتخاب شوند.");
                }

                var alt = AltText.Match(tag.Value);

                if (!alt.Success || alt.Groups[1].Value.Trim().Length == 0)
                {
                    throw new ArgumentException("برای همه‌ی تصاویر داخل متن، متن جایگزین (alt) الزامی است.");
                }
            }

            foreach (Match product in ProductAttribute.Matches(clean))
            {
                if (!Regex.IsMatch(product.Groups[1].Value, @"^\d{1,9}$"))
                {
                    throw new ArgumentException("شناسه‌ی یکی از محصولات داخل متن معتبر نیست.");
                }
            }

            return clean;
        }

        public static List<int> ExtractProductIds(string cleanHtml)
        {
            var ids = new List<int>();

            foreach (Match match in ProductAttribute.Matches(cleanHtml))
            {
                if (int.TryParse(match.Groups[1].Value, out var id) && !ids.Contains(id))
                {
                    ids.Add(id);
                }
            }

            return ids;
        }

        public static List<Guid> ExtractMediaIds(string cleanHtml)
        {
            var ids = new List<Guid>();

            foreach (Match match in MediaSource.Matches(cleanHtml))
            {
                if (!Guid.TryParse(match.Groups[1].Value, out var id))
                {
                    throw new ArgumentException("شناسه‌ی یکی از تصاویر داخل متن معتبر نیست.");
                }

                if (!ids.Contains(id))
                {
                    ids.Add(id);
                }
            }

            return ids;
        }

        public static string ResolveMedia(string cleanHtml)
        {
            return MediaSource.Replace(cleanHtml, match => $"src=\"/api/media/{match.Groups[1].Value}/file\"");
        }

        public static string ToPlainText(string cleanHtml)
        {
            var spaced = BlockEnd.Replace(cleanHtml, " ");

            var text = System.Net.WebUtility.HtmlDecode(Regex.Replace(spaced, "<[^>]*>", " "));

            return Regex.Replace(text, @"\s+", " ").Trim();
        }

        public static bool HasVisibleContent(string cleanHtml)
        {
            return cleanHtml.Contains("<img", StringComparison.OrdinalIgnoreCase)
                || Regex.Replace(cleanHtml, "<[^>]*>", string.Empty).Replace("&nbsp;", " ").Trim().Length > 0;
        }
    }
}
