using AngleSharp.Dom;
using Ganss.Xss;
using Shop_API.Constants;
using System.Text.RegularExpressions;

namespace Shop_API.Logics.Helpers.CommonHelpers
{
    public static class HtmlContentSanitizer
    {
        private static readonly string[] AllowedClasses = ["text-start", "text-center", "text-end", "text-justify", "font-vazir", "font-sans", "font-serif", "font-mono", "text-sm", "text-lg", "blog-figure", "blog-table", "blog-quote", "figure-start", "figure-center", "figure-end", "figure-small", "figure-medium", "figure-large", "figure-full", "color-primary", "color-secondary", "color-accent", "color-muted", "color-danger", "color-success", "color-dark", "highlight-yellow", "highlight-green", "highlight-blue", "highlight-pink", "highlight-orange"];

        private static readonly string[] Directions = ["rtl", "ltr", "auto"];

        private static readonly string[] AllowedCssProperties =
        [
            "color", "background", "background-color", "border", "border-color", "border-style", "border-width",
            "border-radius", "border-top", "border-right", "border-bottom", "border-left",
            "box-shadow", "box-sizing", "display", "position", "top", "right", "bottom", "left",
            "width", "min-width", "max-width", "height", "min-height", "max-height",
            "margin", "margin-top", "margin-right", "margin-bottom", "margin-left",
            "padding", "padding-top", "padding-right", "padding-bottom", "padding-left",
            "font-family", "font-size", "font-style", "font-weight", "line-height",
            "text-align", "text-decoration", "text-transform", "letter-spacing", "white-space",
            "vertical-align", "overflow", "overflow-x", "overflow-y",
            "flex", "flex-basis", "flex-direction", "flex-grow", "flex-shrink", "flex-wrap",
            "align-items", "align-content", "align-self", "justify-content", "gap", "row-gap", "column-gap",
            "grid-template-columns", "grid-template-rows", "grid-column", "grid-row",
            "object-fit", "object-position", "opacity"
        ];

        private static readonly string[] Tags =
        [
            "p", "br", "hr", "h1", "h2", "h3", "h4", "h5", "h6", "strong", "b", "em", "i", "u", "s", "sub", "sup",
            "blockquote", "ul", "ol", "li", "a", "img", "figure", "figcaption", "table", "thead", "tbody", "tfoot",
            "tr", "th", "td", "pre", "code", "span", "div", "section", "article", "main", "header", "footer", "mark"
        ];

        private static readonly string[] Attributes = ["href", "src", "alt", "title", "colspan", "rowspan", "dir", "lang", "data-blog-product", "class", "target", "rel", "width", "height", "style"];

        private static readonly string[] AllowedRel = ["nofollow", "noopener", "noreferrer", "ugc", "sponsored"];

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

            foreach (var cssClass in AllowedClasses)
            {
                sanitizer.AllowedClasses.Add(cssClass);
            }

            foreach (var cssProperty in AllowedCssProperties)
            {
                sanitizer.AllowedCssProperties.Add(cssProperty);
            }

            sanitizer.PostProcessNode += (_, e) =>
            {
                if (e.Node is not IElement element)
                {
                    return;
                }

                var dir = element.GetAttribute("dir");

                if (dir != null && !Directions.Contains(dir.Trim().ToLowerInvariant()))
                {
                    element.RemoveAttribute("dir");
                }

                if (element.LocalName == "a")
                {
                    var target = element.GetAttribute("target");

                    if (target != null && target != "_blank")
                    {
                        element.RemoveAttribute("target");
                    }

                    var tokens = (element.GetAttribute("rel") ?? string.Empty)
                        .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                        .Select(t => t.ToLowerInvariant())
                        .Where(t => AllowedRel.Contains(t))
                        .ToHashSet();

                    if (element.GetAttribute("target") == "_blank")
                    {
                        tokens.Add("noopener");
                        tokens.Add("noreferrer");
                    }

                    if (tokens.Count > 0)
                    {
                        element.SetAttribute("rel", string.Join(' ', tokens));
                    }
                    else
                    {
                        element.RemoveAttribute("rel");
                    }
                }
                else
                {
                    element.RemoveAttribute("target");
                    element.RemoveAttribute("rel");
                }

                foreach (var name in new[] { "width", "height" })
                {
                    var value = element.GetAttribute(name);

                    if (value != null && (element.LocalName != "img" || !Regex.IsMatch(value, @"^\d{1,4}$")))
                    {
                        element.RemoveAttribute(name);
                    }
                }
            };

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
