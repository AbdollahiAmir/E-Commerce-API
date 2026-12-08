namespace Shop_API.Constants
{
    public sealed record ThemeColorDefinition(string Key, string DisplayName, string Group, string DefaultLight, string DefaultDark);

    public static class ThemeColors
    {
        public const string Light = "light";
        public const string Dark = "dark";

        public static readonly IReadOnlyList<ThemeColorDefinition> All =
        [
            new("background", "پس‌زمینه‌ی صفحه", "پایه", "#ffffff", "#0f1115"),
            new("surface", "پس‌زمینه‌ی بخش‌ها", "پایه", "#f7f8fa", "#171a21"),
            new("surface-alt", "پس‌زمینه‌ی دوم بخش‌ها", "پایه", "#eef0f4", "#1f232c"),
            new("border", "حاشیه", "پایه", "#d9dde4", "#2e3440"),
            new("divider", "خط جداکننده", "پایه", "#e8ebf0", "#262b35"),
            new("overlay", "لایه‌ی تیره‌ی پشت پنجره‌ها", "پایه", "#00000080", "#000000b3"),
            new("shadow", "سایه", "پایه", "#0000001f", "#00000066"),
            new("text", "متن اصلی", "متن", "#1c2024", "#e8eaed"),
            new("text-muted", "متن کم‌رنگ", "متن", "#5f6773", "#9aa3b0"),
            new("heading", "عنوان‌ها", "متن", "#101214", "#ffffff"),
            new("link", "پیوند", "متن", "#1d4ed8", "#8ab4ff"),
            new("link-hover", "پیوند هنگام اشاره", "متن", "#1e3a8a", "#b4ceff"),
            new("primary", "دکمه‌ی اصلی", "دکمه", "#2563eb", "#4f83f1"),
            new("primary-hover", "دکمه‌ی اصلی هنگام اشاره", "دکمه", "#1d4ed8", "#6b98f5"),
            new("on-primary", "متن دکمه‌ی اصلی", "دکمه", "#ffffff", "#0b1020"),
            new("secondary", "دکمه‌ی فرعی", "دکمه", "#e5e7eb", "#2e3440"),
            new("secondary-hover", "دکمه‌ی فرعی هنگام اشاره", "دکمه", "#d1d5db", "#3b4252"),
            new("on-secondary", "متن دکمه‌ی فرعی", "دکمه", "#1c2024", "#e8eaed"),
            new("accent", "رنگ تأکیدی", "دکمه", "#f59e0b", "#fbbf24"),
            new("disabled-background", "پس‌زمینه‌ی غیرفعال", "دکمه", "#e5e7eb", "#262b35"),
            new("disabled-text", "متن غیرفعال", "دکمه", "#9ca3af", "#6b7280"),
            new("input-background", "پس‌زمینه‌ی فیلد", "فرم", "#ffffff", "#12151b"),
            new("input-text", "متن فیلد", "فرم", "#1c2024", "#e8eaed"),
            new("input-border", "حاشیه‌ی فیلد", "فرم", "#c7ccd5", "#3b4252"),
            new("input-placeholder", "متن راهنمای فیلد", "فرم", "#8a929e", "#737c8a"),
            new("focus-ring", "حاشیه‌ی فوکوس", "فرم", "#3b82f6", "#8ab4ff"),
            new("header-background", "پس‌زمینه‌ی سربرگ", "سربرگ و پابرگ", "#ffffff", "#13161c"),
            new("header-text", "متن سربرگ", "سربرگ و پابرگ", "#1c2024", "#e8eaed"),
            new("footer-background", "پس‌زمینه‌ی پابرگ", "سربرگ و پابرگ", "#111827", "#0a0c10"),
            new("footer-text", "متن پابرگ", "سربرگ و پابرگ", "#d1d5db", "#b6bdc9"),
            new("card-background", "پس‌زمینه‌ی کارت", "فروشگاه", "#ffffff", "#171a21"),
            new("card-border", "حاشیه‌ی کارت", "فروشگاه", "#e5e7eb", "#2e3440"),
            new("price", "قیمت", "فروشگاه", "#101214", "#ffffff"),
            new("price-old", "قیمت قبلی (خط‌خورده)", "فروشگاه", "#8a929e", "#737c8a"),
            new("badge-background", "پس‌زمینه‌ی برچسب تخفیف", "فروشگاه", "#dc2626", "#f87171"),
            new("badge-text", "متن برچسب تخفیف", "فروشگاه", "#ffffff", "#1a0b0b"),
            new("rating-star", "ستاره‌ی امتیاز", "فروشگاه", "#f59e0b", "#fbbf24"),
            new("skeleton", "جایگاه بارگذاری", "فروشگاه", "#e5e7eb", "#262b35"),
            new("success", "موفقیت", "پیام‌ها", "#15803d", "#4ade80"),
            new("success-background", "پس‌زمینه‌ی موفقیت", "پیام‌ها", "#dcfce7", "#12291c"),
            new("warning", "هشدار", "پیام‌ها", "#a16207", "#facc15"),
            new("warning-background", "پس‌زمینه‌ی هشدار", "پیام‌ها", "#fef9c3", "#2b2410"),
            new("error", "خطا", "پیام‌ها", "#b91c1c", "#f87171"),
            new("error-background", "پس‌زمینه‌ی خطا", "پیام‌ها", "#fee2e2", "#2d1517"),
            new("info", "اطلاع", "پیام‌ها", "#0369a1", "#38bdf8"),
            new("info-background", "پس‌زمینه‌ی اطلاع", "پیام‌ها", "#e0f2fe", "#0f2533")
        ];
    }
}