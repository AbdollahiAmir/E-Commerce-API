namespace Shop_API.Constants
{
    public static class SettingKeys
    {
        public const string ReturnWindowDays = "orders.returnWindowDays";
        public const string PaymentWindowMinutes = "orders.paymentWindowMinutes";
        public const string MaxPendingOrdersPerUser = "orders.maxPendingOrdersPerUser";
        public const string UnusedMediaRetentionHours = "media.unusedRetentionHours";
        public const string UnusedFileRetentionHours = "files.unusedRetentionHours";
        public const string LoginHistoryRetentionDays = "security.loginHistoryRetentionDays";
        public const string AuditRetentionDays = "security.auditRetentionDays";
        public const string DashboardMaxShortcuts = "dashboard.maxShortcuts";
        public const string BlogAutoApproveComments = "blog.autoApproveComments";

        public static readonly IReadOnlyList<SettingDefinition> All =
        [
            new(ReturnWindowDays, "مهلت مرجوعی (روز)", "سفارش", 7, 0, 365),
            new(PaymentWindowMinutes, "مهلت پرداخت سفارش (دقیقه)", "سفارش", 15, 5, 1440),
            new(MaxPendingOrdersPerUser, "حداکثر سفارش پرداخت‌نشده‌ی هر کاربر", "سفارش", 3, 1, 20),
            new(UnusedMediaRetentionHours, "حذف خودکار رسانه‌ی بی‌استفاده پس از (ساعت، ۰ = غیرفعال)", "رسانه", 0, 0, 8760),
            new(UnusedFileRetentionHours, "حذف خودکار فایل بی‌استفاده پس از (ساعت، ۰ = غیرفعال)", "فایل", 0, 0, 8760),
            new(LoginHistoryRetentionDays, "نگه‌داری تاریخچه‌ی ورود (روز)", "امنیت", 180, 7, 3650),
            new(AuditRetentionDays, "نگه‌داری تاریخچه‌ی تغییرات کاربران و نقش‌ها (روز، ۰ = همیشه)", "امنیت", 0, 0, 3650),
            new(DashboardMaxShortcuts, "حداکثر تعداد میانبر داشبورد برای هر کاربر", "داشبورد", 8, 1, 24),
            new(BlogAutoApproveComments, "تأیید خودکار نظرات بلاگ (۱ = فعال، ۰ = نیاز به تأیید مدیر)", "بلاگ", 0, 0, 1)
        ];
    }
}
