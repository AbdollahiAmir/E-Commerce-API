using Shop_API.DTOs.PageDTOs;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Shop_API.Logics.Helpers.PageHelpers
{
    public static class EmbedUrlParser
    {
        private static readonly HashSet<string> OsmHosts = ["openstreetmap.org", "www.openstreetmap.org"];

        private static readonly HashSet<string> GoogleHosts = ["google.com", "www.google.com", "maps.google.com"];

        private static readonly HashSet<string> YoutubeHosts = ["youtube.com", "www.youtube.com", "m.youtube.com", "youtube-nocookie.com", "www.youtube-nocookie.com"];

        private static readonly HashSet<string> AparatHosts = ["aparat.com", "www.aparat.com"];

        private static readonly Regex OsmFragment = new(@"map=(\d{1,2})/(-?\d{1,3}(?:\.\d+)?)/(-?\d{1,3}(?:\.\d+)?)", RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private static readonly Regex GoogleAt = new(@"@(-?\d{1,3}(?:\.\d+)?),(-?\d{1,3}(?:\.\d+)?)(?:,(\d{1,2})(?:\.\d+)?z)?", RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private static readonly Regex Pair = new(@"^(-?\d{1,3}(?:\.\d+)?),\s*(-?\d{1,3}(?:\.\d+)?)$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private static readonly Regex YoutubeId = new(@"^[A-Za-z0-9_-]{11}$", RegexOptions.Compiled);

        private static readonly Regex AparatId = new(@"^[A-Za-z0-9]{3,20}$", RegexOptions.Compiled);

        private static readonly Regex AparatEmbed = new(@"^/video/video/embed/videohash/([A-Za-z0-9]{3,20})/vt/frame/?$", RegexOptions.Compiled);

        private static bool TryHttps(string url, out Uri uri)
        {
            return Uri.TryCreate(url, UriKind.Absolute, out uri!) && uri.Scheme == Uri.UriSchemeHttps && uri.UserInfo.Length == 0;
        }

        private static bool TryNumber(string text, out double value)
        {
            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        private static bool Valid(double lat, double lng) => lat is >= -90 and <= 90 && lng is >= -180 and <= 180;

        public static bool TryParseMap(string url, out double lat, out double lng, out int? zoom)
        {
            lat = lng = 0;

            zoom = null;

            if (!TryHttps(url, out var uri))
            {
                return false;
            }

            var host = uri.Host.ToLowerInvariant();

            if (OsmHosts.Contains(host))
            {
                var fragment = OsmFragment.Match(uri.Fragment);

                if (fragment.Success && TryNumber(fragment.Groups[2].Value, out lat) && TryNumber(fragment.Groups[3].Value, out lng) && Valid(lat, lng))
                {
                    zoom = Clamp(int.Parse(fragment.Groups[1].Value, CultureInfo.InvariantCulture));

                    return true;
                }

                var query = System.Web.HttpUtility.ParseQueryString(uri.Query);

                if (query["mlat"] is { } mlat && query["mlon"] is { } mlon && TryNumber(mlat, out lat) && TryNumber(mlon, out lng) && Valid(lat, lng))
                {
                    zoom = int.TryParse(query["zoom"], NumberStyles.Integer, CultureInfo.InvariantCulture, out var z) ? Clamp(z) : null;

                    return true;
                }

                return false;
            }

            if (GoogleHosts.Contains(host) && uri.AbsolutePath.StartsWith("/maps", StringComparison.OrdinalIgnoreCase))
            {
                var at = GoogleAt.Match(Uri.UnescapeDataString(uri.AbsolutePath));

                if (at.Success && TryNumber(at.Groups[1].Value, out lat) && TryNumber(at.Groups[2].Value, out lng) && Valid(lat, lng))
                {
                    zoom = at.Groups[3].Success ? Clamp(int.Parse(at.Groups[3].Value, CultureInfo.InvariantCulture)) : null;

                    return true;
                }

                var query = System.Web.HttpUtility.ParseQueryString(uri.Query);

                foreach (var key in new[] { "q", "query", "ll" })
                {
                    var pair = Pair.Match(query[key] ?? string.Empty);

                    if (pair.Success && TryNumber(pair.Groups[1].Value, out lat) && TryNumber(pair.Groups[2].Value, out lng) && Valid(lat, lng))
                    {
                        return true;
                    }
                }
            }

            lat = lng = 0;

            return false;
        }

        private static int? Clamp(int zoom) => zoom is >= 1 and <= 19 ? zoom : null;

        public static bool TryParseVideo(string url, out VideoProvider provider, out string videoId)
        {
            provider = VideoProvider.Aparat;

            videoId = string.Empty;

            if (!TryHttps(url, out var uri))
            {
                return false;
            }

            var host = uri.Host.ToLowerInvariant();

            var segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);

            if (host is "youtu.be" or "www.youtu.be")
            {
                if (segments.Length >= 1 && YoutubeId.IsMatch(segments[0]))
                {
                    provider = VideoProvider.Youtube;

                    videoId = segments[0];

                    return true;
                }

                return false;
            }

            if (YoutubeHosts.Contains(host))
            {
                string? candidate = null;

                if (segments.Length == 1 && segments[0] == "watch")
                {
                    candidate = System.Web.HttpUtility.ParseQueryString(uri.Query)["v"];
                }
                else if (segments.Length == 2 && segments[0] is "embed" or "shorts" or "live")
                {
                    candidate = segments[1];
                }

                if (candidate != null && YoutubeId.IsMatch(candidate))
                {
                    provider = VideoProvider.Youtube;

                    videoId = candidate;

                    return true;
                }

                return false;
            }

            if (AparatHosts.Contains(host))
            {
                if (segments.Length == 2 && segments[0] == "v" && AparatId.IsMatch(segments[1]))
                {
                    videoId = segments[1];

                    return true;
                }

                var embed = AparatEmbed.Match(uri.AbsolutePath);

                if (embed.Success)
                {
                    videoId = embed.Groups[1].Value;

                    return true;
                }
            }

            return false;
        }
    }
}
