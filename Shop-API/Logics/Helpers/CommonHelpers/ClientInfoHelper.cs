namespace Shop_API.Logics.Helpers.CommonHelpers
{
    public static class ClientInfoHelper
    {
        private const int MaxUserAgentLength = 300;

        public static string? Ip(HttpContext? context)
        {
            var address = context?.Connection.RemoteIpAddress;

            if (address == null)
            {
                return null;
            }

            return address.IsIPv4MappedToIPv6 ? address.MapToIPv4().ToString() : address.ToString();
        }

        public static string? UserAgent(HttpContext? context)
        {
            var value = context?.Request.Headers.UserAgent.ToString().Trim();

            if (string.IsNullOrEmpty(value))
            {
                return null;
            }

            return value.Length > MaxUserAgentLength ? value[..MaxUserAgentLength] : value;
        }

        public static string Describe(string? userAgent)
        {
            if (string.IsNullOrWhiteSpace(userAgent))
            {
                return "نامشخص";
            }

            var browser = userAgent switch
            {
                _ when userAgent.Contains("Edg/", StringComparison.Ordinal) => "Edge",
                _ when userAgent.Contains("OPR/", StringComparison.Ordinal) => "Opera",
                _ when userAgent.Contains("Firefox/", StringComparison.Ordinal) => "Firefox",
                _ when userAgent.Contains("Chrome/", StringComparison.Ordinal) => "Chrome",
                _ when userAgent.Contains("Safari/", StringComparison.Ordinal) => "Safari",
                _ => "مرورگر نامشخص"
            };

            var system = userAgent switch
            {
                _ when userAgent.Contains("Windows", StringComparison.Ordinal) => "Windows",
                _ when userAgent.Contains("Android", StringComparison.Ordinal) => "Android",
                _ when userAgent.Contains("iPhone", StringComparison.Ordinal) || userAgent.Contains("iPad", StringComparison.Ordinal) => "iOS",
                _ when userAgent.Contains("Mac OS X", StringComparison.Ordinal) => "macOS",
                _ when userAgent.Contains("Linux", StringComparison.Ordinal) => "Linux",
                _ => "سیستم‌عامل نامشخص"
            };

            return $"{browser} · {system}";
        }
    }
}
