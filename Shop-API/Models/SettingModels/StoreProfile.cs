namespace Shop_API.Models.SettingModels
{
    public class StoreProfile
    {
        public const int SingletonId = 1;

        public int Id { get; set; } = SingletonId;

        public string Name { get; set; } = string.Empty;

        public string? ShortName { get; set; }

        public string? Tagline { get; set; }

        public string? ShortDescription { get; set; }

        public string? Domain { get; set; }

        public string? Phone { get; set; }

        public string? Email { get; set; }

        public string? Address { get; set; }

        public string? ResponseHours { get; set; }

        public string SocialLinks { get; set; } = "[]";

        public int? UpdatedByUserId { get; set; }

        public DateTime UpdatedAt { get; set; }

        public byte[] RowVersion { get; set; } = null!;
    }
}
