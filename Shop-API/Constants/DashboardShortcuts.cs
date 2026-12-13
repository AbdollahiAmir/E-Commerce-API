namespace Shop_API.Constants
{
    public enum ShortcutKind
    {
        Menu = 0,
        Report = 1
    }

    public sealed record ShortcutInfo(string Key, string Title, string Group, ShortcutKind Kind, string Permission);

    public static class DashboardShortcuts
    {
        public static readonly IReadOnlyList<ShortcutInfo> All =
        [
            new("menu.products", "محصولات", "فروشگاه", ShortcutKind.Menu, Permissions.Products.View),
            new("menu.brands", "برندها", "فروشگاه", ShortcutKind.Menu, Permissions.BrandRead),
            new("menu.categories", "دسته‌بندی‌ها", "فروشگاه", ShortcutKind.Menu, Permissions.CategoryRead),
            new("menu.discounts", "کدهای تخفیف", "فروشگاه", ShortcutKind.Menu, Permissions.Discounts.View),
            new("menu.shipping", "ارسال و هزینه‌ی حمل", "فروشگاه", ShortcutKind.Menu, Permissions.Shipping.Manage),
            new("menu.orders", "سفارش‌ها", "فروش", ShortcutKind.Menu, Permissions.Orders.View),
            new("menu.returns", "مرجوعی‌ها", "فروش", ShortcutKind.Menu, Permissions.Orders.View),
            new("menu.blog.posts", "مطالب بلاگ", "بلاگ", ShortcutKind.Menu, Permissions.BlogAny),
            new("menu.blog.taxonomy", "دسته‌بندی و تگ بلاگ", "بلاگ", ShortcutKind.Menu, Permissions.BlogTaxonomyRead),
            new("menu.blog.comments", "نظرات بلاگ", "بلاگ", ShortcutKind.Menu, Permissions.Blog.Comments),
            new("menu.media", "مدیاسنتر", "محتوا", ShortcutKind.Menu, Permissions.MediaPicker),
            new("menu.files", "فایل‌منیجر", "محتوا", ShortcutKind.Menu, Permissions.FilePicker),
            new("menu.seo", "سئو", "محتوا", ShortcutKind.Menu, Permissions.SeoRead),
            new("menu.pages", "صفحه‌ساز", "محتوا", ShortcutKind.Menu, Permissions.Pages.View),
            new("menu.contact-messages", "پیام‌های تماس", "محتوا", ShortcutKind.Menu, Permissions.Contact.View),
            new("menu.users", "کاربران", "کاربران", ShortcutKind.Menu, Permissions.Users.View),
            new("menu.roles", "نقش‌ها و مجوزها", "کاربران", ShortcutKind.Menu, Permissions.Users.Manage),
            new("menu.security", "امنیت و نشست‌ها", "کاربران", ShortcutKind.Menu, Permissions.Security.View),
            new("menu.settings", "تنظیمات سایت", "سیستم", ShortcutKind.Menu, Permissions.Settings.Manage),

            new("report.summary", "خلاصه‌ی فروش", "گزارش‌ها", ShortcutKind.Report, Permissions.Orders.View),
            new("report.sales-trend", "روند فروش", "گزارش‌ها", ShortcutKind.Report, Permissions.Orders.View),
            new("report.sales-breakdown", "تفکیک فروش", "گزارش‌ها", ShortcutKind.Report, Permissions.Orders.View),
            new("report.operations", "گزارش عملیات", "گزارش‌ها", ShortcutKind.Report, Permissions.Orders.View),
            new("report.top-products", "پرفروش‌ترین محصولات", "گزارش‌ها", ShortcutKind.Report, Permissions.Orders.View + "|" + Permissions.Products.View),
            new("report.inventory", "گزارش موجودی", "گزارش‌ها", ShortcutKind.Report, Permissions.Products.View),
            new("report.customers", "گزارش مشتریان", "گزارش‌ها", ShortcutKind.Report, Permissions.Users.View),
            new("report.discounts", "گزارش کدهای تخفیف", "گزارش‌ها", ShortcutKind.Report, Permissions.Discounts.View),
            new("report.views-trend", "روند بازدید صفحات", "گزارش‌ها", ShortcutKind.Report, Permissions.SeoRead),
            new("report.views-top", "پربازدیدترین صفحات", "گزارش‌ها", ShortcutKind.Report, Permissions.SeoRead)
        ];

        public static readonly IReadOnlyDictionary<string, ShortcutInfo> ByKey = All.ToDictionary(s => s.Key, StringComparer.Ordinal);
    }
}
