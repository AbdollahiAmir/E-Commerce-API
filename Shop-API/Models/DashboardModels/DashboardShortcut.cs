namespace Shop_API.Models.DashboardModels
{
    public class DashboardShortcut
    {
        public int UserId { get; set; }

        public string ShortcutKey { get; set; } = null!;

        public int SortOrder { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
