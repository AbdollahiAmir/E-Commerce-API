namespace Shop_API.Constants
{
    public static class EditorOptions
    {
        public static readonly IReadOnlyList<string> Palette = ["none", "primary", "secondary", "accent", "surface", "muted", "dark"];

        public static readonly IReadOnlyList<string> Spacing = ["none", "xs", "sm", "md", "lg", "xl"];

        public static readonly IReadOnlyList<string> Radius = ["none", "sm", "md", "lg", "full"];

        public static readonly IReadOnlyList<string> Shadow = ["none", "sm", "md", "lg"];

        public static readonly IReadOnlyList<string> BorderWidth = ["none", "thin", "medium", "thick"];

        public static readonly IReadOnlyList<string> BorderStyle = ["solid", "dashed", "dotted"];

        public static readonly IReadOnlyList<string> ContentWidth = ["narrow", "normal", "wide", "full"];

        public static readonly IReadOnlyList<string> TextAlign = ["start", "center", "end"];

        public static readonly IReadOnlyList<string> VerticalAlign = ["start", "center", "end", "stretch"];

        public static readonly IReadOnlyList<string> StackOn = ["none", "mobile", "tablet"];

        public static readonly IReadOnlyList<string> Direction = ["row", "column", "rowReverse", "columnReverse"];

        public static readonly IReadOnlyList<string> Wrap = ["nowrap", "wrap", "wrapReverse"];

        public static readonly IReadOnlyList<string> JustifyContent = ["start", "center", "end", "spaceBetween", "spaceAround", "spaceEvenly"];

        public static readonly IReadOnlyList<string> AlignItems = ["start", "center", "end", "stretch", "baseline"];

        public static readonly IReadOnlyList<string> AlignContent = ["start", "center", "end", "spaceBetween", "spaceAround", "stretch"];

        public static readonly IReadOnlyList<string> AlignSelf = ["auto", "start", "center", "end", "stretch", "baseline"];

        public static readonly IReadOnlyList<string> SizeUnits = ["px", "%", "rem", "vh"];

        public const double MaxFlexFactor = 12;

        public const int MaxOrder = 50;

        public static readonly IReadOnlyList<string> Overlay = ["none", "light", "dark"];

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
