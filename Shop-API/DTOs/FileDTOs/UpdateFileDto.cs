using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.FileDTOs
{
    public class UpdateFileDto
    {
        [Required(ErrorMessage = "نسخه‌ی فایل الزامی است.")]
        public byte[] RowVersion { get; set; } = null!;

        [Required(ErrorMessage = "عنوان فایل الزامی است.")]
        [StringLength(200, ErrorMessage = "عنوان فایل نباید بیشتر از ۲۰۰ کاراکتر باشد.")]
        public string Title { get; set; } = null!;
    }
}
