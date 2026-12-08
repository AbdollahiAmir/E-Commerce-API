using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.SiteDTOs
{
    public class EditThemePaletteDto
    {
        [Required(ErrorMessage = "فهرست رنگ‌ها الزامی است.")]
        public Dictionary<string, string> Colors { get; set; } = null!;

        [Required(ErrorMessage = "نسخه‌ی رکورد (rowVersion) الزامی است.")]
        public string RowVersion { get; set; } = null!;
    }
}