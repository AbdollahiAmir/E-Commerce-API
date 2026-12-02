namespace Shop_API.Constants
{
    public sealed record SettingDefinition(string Key, string DisplayName, string Group, int DefaultValue, int Min, int Max);

    public static class SettingKeys
    {
        public const string ReturnWindowDays = "orders.returnWindowDays";
        public const string PaymentWindowMinutes = "orders.paymentWindowMinutes";
        public const string MaxPendingOrdersPerUser = "orders.maxPendingOrdersPerUser";

        public static readonly IReadOnlyList<SettingDefinition> All =
        [
            new(ReturnWindowDays, "مهلت مرجوعی (روز)", "سفارش", 7, 0, 365),
            new(PaymentWindowMinutes, "مهلت پرداخت سفارش (دقیقه)", "سفارش", 15, 5, 1440),
            new(MaxPendingOrdersPerUser, "حداکثر سفارش پرداخت‌نشده‌ی هر کاربر", "سفارش", 3, 1, 20)
        ];
    }
}