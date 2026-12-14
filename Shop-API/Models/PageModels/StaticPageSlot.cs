using Shop_API.Models.MediaModels;

namespace Shop_API.Models.PageModels
{
    public enum StaticSlotType { Text, Link, Image }

    public class StaticPageSlot
    {
        public int Id { get; set; }

        public string PageKey { get; set; } = null!;

        public string SlotKey { get; set; } = null!;

        public StaticSlotType Type { get; set; }

        public string? Text { get; set; }

        public string? Url { get; set; }

        public Guid? MediaId { get; set; }

        public Media? Media { get; set; }

        public string? Alt { get; set; }

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public int? UpdatedByUserId { get; set; }
    }
}
