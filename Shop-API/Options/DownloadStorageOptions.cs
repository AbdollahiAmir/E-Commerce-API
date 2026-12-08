namespace Shop_API.Options
{
    public class DownloadStorageOptions
    {
        public const string SectionName = "DownloadStorage";

        public string Folder { get; set; } = "downloads";

        public long MaxUploadBytes { get; set; } = 500L * 1024 * 1024;

        public int LinkLifetimeMinutes { get; set; } = 5;

        public string[] AllowedExtensions { get; set; } = [];
    }
}
