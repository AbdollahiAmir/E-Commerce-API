using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.SettingDTOs
{
    public class SettingDto
    {
        public string Key { get; set; } = null!;

        public string DisplayName { get; set; } = null!;

        public string Group { get; set; } = null!;

        public int Value { get; set; }

        public int DefaultValue { get; set; }

        public int Min { get; set; }

        public int Max { get; set; }

        public DateTime? UpdatedAt { get; set; }
    }

    public class EditSettingDto
    {
        [Required(ErrorMessage = "مقدار تنظیم الزامی است.")]
        public int? Value { get; set; }
    }
}