namespace Shop_API.Constants
{
    public sealed record SettingDefinition(string Key, string DisplayName, string Group, int DefaultValue, int Min, int Max);

    public static class SettingKeys
    {
        public const string ReturnWindowDays = "orders.returnWindowDays";

        public static readonly IReadOnlyList<SettingDefinition> All =
        [
            new(ReturnWindowDays, "مهلت مرجوعی (روز)", "سفارش", 7, 0, 365)
        ];
    }
}