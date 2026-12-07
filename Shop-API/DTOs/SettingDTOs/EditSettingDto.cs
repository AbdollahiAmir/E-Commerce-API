using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.SettingDTOs
{
    public class EditSettingDto
    {
        [Required(ErrorMessage = "مقدار تنظیم الزامی است.")]
        public int? Value { get; set; }
    }
}
