namespace Shop_API.DTOs.FileDTOs
{
    public class FileSettingsDto
    {
        public long MaxUploadBytes { get; set; }

        public IReadOnlyList<string> AllowedExtensions { get; set; } = [];
    }
}
