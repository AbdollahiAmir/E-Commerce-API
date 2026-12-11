using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.DashboardDTOs
{
    public class ShortcutDto
    {
        public string Key { get; set; } = null!;

        public string Title { get; set; } = null!;

        public string Group { get; set; } = null!;

        public string Kind { get; set; } = null!;
    }

    public class ShortcutSelectionDto
    {
        public int MaxShortcuts { get; set; }

        public List<ShortcutDto> Items { get; set; } = [];
    }

    public class SaveShortcutsDto
    {
        [Required(ErrorMessage = "فهرست میانبرها الزامی است.")]
        [MaxLength(100, ErrorMessage = "تعداد میانبرها بیش از حد مجاز است.")]
        public List<string> Keys { get; set; } = [];
    }
}
