namespace Shop_API.DTOs.DownloadDTOs
{
    public class ProductFileSettingsDto
    {
        public long MaxUploadBytes { get; set; }

        public int MaxFilesPerProduct { get; set; }

        public IReadOnlyList<string> AllowedExtensions { get; set; } = [];
    }
}
