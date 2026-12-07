namespace Shop_API.Constants
{
    public sealed record SettingDefinition(string Key, string DisplayName, string Group, int DefaultValue, int Min, int Max);
}
