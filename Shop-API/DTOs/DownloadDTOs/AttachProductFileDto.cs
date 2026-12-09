using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.DownloadDTOs
{
    public class AttachProductFileDto
    {
        [Required(ErrorMessage = "شناسه‌ی فایل الزامی است.")]
        public Guid FileId { get; set; }

        [StringLength(200, ErrorMessage = "عنوان فایل نباید بیشتر از ۲۰۰ کاراکتر باشد.")]
        public string? Title { get; set; }
    }
}
