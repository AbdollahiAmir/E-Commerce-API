
namespace Shop_API.Constants
{
    public sealed record ThemeColorDefinition(string Key, string DisplayName, string Group, string DefaultLight, string DefaultDark);

    public static class ThemeColors
    {
        public const string Light = "light";
        public const string Dark = "dark";

        public static readonly IReadOnlyList<ThemeColorDefinition> All =
        [
            new("background", "پس‌زمینه‌ی صفحه", "پایه", "#F8F9F7", "#111713"),
            new("surface", "پس‌زمینه‌ی بخش‌ها", "پایه", "#F0F3EF", "#19211C"),
            new("surface-alt", "پس‌زمینه‌ی دوم بخش‌ها", "پایه", "#E6EBE6", "#222D26"),
            new("border", "حاشیه", "پایه", "#D5DDD5", "#35443A"),
            new("divider", "خط جداکننده", "پایه", "#E4E9E3", "#29352D"),
            new("overlay", "لایه‌ی تیره‌ی پشت پنجره‌ها", "پایه", "#00000080", "#000000B3"),
            new("shadow", "سایه", "پایه", "#26382D1F", "#00000066"),

            new("text", "متن اصلی", "متن", "#29332D", "#E2E9E2"),
            new("text-muted", "متن کم‌رنگ", "متن", "#748078", "#A1ADA3"),
            new("heading", "عنوان‌ها", "متن", "#202B24", "#F3F6F2"),
            new("link", "پیوند", "متن", "#536B5E", "#A2BFAE"),
            new("link-hover", "پیوند هنگام اشاره", "متن", "#3E5648", "#C0D4C5"),

            new("primary", "دکمه‌ی اصلی", "دکمه", "#687C72", "#8EA99A"),
            new("primary-hover", "دکمه‌ی اصلی هنگام اشاره", "دکمه", "#566A60", "#A2BBAE"),
            new("on-primary", "متن دکمه‌ی اصلی", "دکمه", "#FFFFFF", "#17231B"),
            new("secondary", "دکمه‌ی فرعی", "دکمه", "#E4EAE4", "#2D3B32"),
            new("secondary-hover", "دکمه‌ی فرعی هنگام اشاره", "دکمه", "#D5DED5", "#3B4B40"),
            new("on-secondary", "متن دکمه‌ی فرعی", "دکمه", "#29332D", "#E5ECE5"),
            new("accent", "رنگ تأکیدی", "دکمه", "#B77B52", "#D39A70"),
            new("disabled-background", "پس‌زمینه‌ی غیرفعال", "دکمه", "#E5E9E4", "#29332C"),
            new("disabled-text", "متن غیرفعال", "دکمه", "#A0AAA1", "#707E73"),

            new("input-background", "پس‌زمینه‌ی فیلد", "فرم", "#FFFFFF", "#172019"),
            new("input-text", "متن فیلد", "فرم", "#29332D", "#E2E9E2"),
            new("input-border", "حاشیه‌ی فیلد", "فرم", "#C8D2C9", "#405044"),
            new("input-placeholder", "متن راهنمای فیلد", "فرم", "#8D9990", "#829087"),
            new("focus-ring", "حاشیه‌ی فوکوس", "فرم", "#829A8B", "#A2BFAE"),

            new("header-background", "پس‌زمینه‌ی سربرگ", "سربرگ و پابرگ", "#F8F9F7", "#151E18"),
            new("header-text", "متن سربرگ", "سربرگ و پابرگ", "#29332D", "#E2E9E2"),
            new("footer-background", "پس‌زمینه‌ی پابرگ", "سربرگ و پابرگ", "#26382E", "#0C120E"),
            new("footer-text", "متن پابرگ", "سربرگ و پابرگ", "#E1E9E1", "#C3CEC4"),

            new("card-background", "پس‌زمینه‌ی کارت", "فروشگاه", "#FFFFFF", "#19211C"),
            new("card-border", "حاشیه‌ی کارت", "فروشگاه", "#E0E6DF", "#35443A"),
            new("price", "قیمت", "فروشگاه", "#293D31", "#E4EEE5"),
            new("price-old", "قیمت قبلی (خط‌خورده)", "فروشگاه", "#89948B", "#89978C"),
            new("badge-background", "پس‌زمینه‌ی برچسب تخفیف", "فروشگاه", "#A94F46", "#C76C61"),
            new("badge-text", "متن برچسب تخفیف", "فروشگاه", "#FFFFFF", "#FFFFFF"),
            new("rating-star", "ستاره‌ی امتیاز", "فروشگاه", "#C28B4F", "#D5A76B"),
            new("skeleton", "جایگاه بارگذاری", "فروشگاه", "#E6EBE5", "#2B382F"),

            new("success", "موفقیت", "پیام‌ها", "#397B52", "#83C99A"),
            new("success-background", "پس‌زمینه‌ی موفقیت", "پیام‌ها", "#E5F1E7", "#1C3324"),
            new("warning", "هشدار", "پیام‌ها", "#94651D", "#E6BE70"),
            new("warning-background", "پس‌زمینه‌ی هشدار", "پیام‌ها", "#F6EEDB", "#392D19"),
            new("error", "خطا", "پیام‌ها", "#AE4944", "#E58C83"),
            new("error-background", "پس‌زمینه‌ی خطا", "پیام‌ها", "#F7E7E4", "#3A211F"),
            new("info", "اطلاع", "پیام‌ها", "#477B83", "#83C4CC"),
            new("info-background", "پس‌زمینه‌ی اطلاع", "پیام‌ها", "#E5F0F0", "#1C3033")
        ];
    }
}
