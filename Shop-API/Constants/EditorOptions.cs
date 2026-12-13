namespace Shop_API.Constants
{
    public static class EditorOptions
    {
        public static readonly IReadOnlyList<string> Palette = ["none", "primary", "secondary", "accent", "surface", "muted", "dark"];

        public static readonly IReadOnlyList<string> Icons =
        [
            "truck", "shield", "star", "heart", "clock", "phone", "mail", "map-pin", "gift", "credit-card", "headset", "check",
            "award", "users", "package", "percent", "refresh", "lock", "thumbs-up", "globe", "tag", "zap", "leaf", "wallet"
        ];

        public static readonly IReadOnlyList<string> AllowedClasses = BuildClasses();

        private static string[] BuildClasses()
        {
            var classes = new List<string>
            {
                "text-start", "text-center", "text-end", "text-justify",
                "font-vazir", "font-sans", "font-serif", "font-mono",
                "text-sm", "text-lg",
                "blog-figure", "blog-table", "blog-quote",
                "figure-start", "figure-center", "figure-end",
                "figure-small", "figure-medium", "figure-large", "figure-full"
            };

            foreach (var color in new[] { "primary", "secondary", "accent", "muted", "danger", "success", "dark" })
            {
                classes.Add("color-" + color);
            }

            foreach (var color in new[] { "yellow", "green", "blue", "pink", "orange" })
            {
                classes.Add("highlight-" + color);
            }

            return classes.ToArray();
        }

        public static readonly IReadOnlyList<string> Directions = ["rtl", "ltr", "auto"];
    }
}
