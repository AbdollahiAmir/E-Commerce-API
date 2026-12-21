using System.Net;
using System.Text.RegularExpressions;

namespace Shop_API.Logics.Helpers.SiteHelpers
{
    public static class EnamadCodeParser
    {
        private const string InvalidMessage = "کد اینماد معتبر نیست. کد کامل را همان‌طور که از پنل اینماد دریافت کرده‌اید وارد کنید.";

        private static readonly Regex LinkPattern = new(
            @"href\s*=\s*[""']https://trustseal\.enamad\.ir/\?id=(?<id>[0-9]{1,20})&code=(?<code>[A-Za-z0-9]{1,100})[""']",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
            TimeSpan.FromSeconds(1));

        private static readonly Regex ImagePattern = new(
            @"src\s*=\s*[""']https://trustseal\.enamad\.ir/logo\.aspx\?id=(?<id>[0-9]{1,20})&code=(?<code>[A-Za-z0-9]{1,100})[""']",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
            TimeSpan.FromSeconds(1));

        public static (string Id, string AuthCode) Parse(string snippet)
        {
            var html = WebUtility.HtmlDecode(snippet);

            var link = LinkPattern.Match(html);
            var image = ImagePattern.Match(html);

            if (!link.Success || !image.Success
                || link.Groups["id"].Value != image.Groups["id"].Value
                || link.Groups["code"].Value != image.Groups["code"].Value)
            {
                throw new ArgumentException(InvalidMessage);
            }

            return (link.Groups["id"].Value, link.Groups["code"].Value);
        }

        public static string LinkUrl(string id, string authCode)
            => $"https://trustseal.enamad.ir/?id={id}&Code={authCode}";

        public static string ImageUrl(string id, string authCode)
            => $"https://trustseal.enamad.ir/logo.aspx?id={id}&Code={authCode}";

        public static string BuildHtml(string id, string authCode)
            => $"<a referrerpolicy='origin' target='_blank' href='{LinkUrl(id, authCode)}'>"
             + $"<img referrerpolicy='origin' src='{ImageUrl(id, authCode)}' alt='' style='cursor:pointer' code='{authCode}'></a>";
    }
}