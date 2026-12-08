namespace Shop_API.DTOs.DownloadDTOs
{
    public class DownloadLinkDto
    {
        public string Url { get; set; } = null!;

        public bool IsExternal { get; set; }
    }
}
