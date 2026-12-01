namespace Shop_API.Models.SettingModels
{
    public class AppSetting
    {
        public string Key { get; set; } = null!;

        public string Value { get; set; } = null!;

        public int? UpdatedByUserId { get; set; }

        public DateTime UpdatedAt { get; set; }
    }
}