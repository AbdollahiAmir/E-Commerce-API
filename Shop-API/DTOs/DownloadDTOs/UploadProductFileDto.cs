using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.DownloadDTOs
{
    public class UploadProductFileDto
    {
        [Required(ErrorMessage = "عنوان فایل الزامی است.")]
        [StringLength(200, ErrorMessage = "عنوان فایل نباید بیشتر از ۲۰۰ کاراکتر باشد.")]
        public string Title { get; set; } = null!;

        [Required(ErrorMessage = "لطفاً یک فایل انتخاب کنید.")]
        public IFormFile File { get; set; } = null!;
    }
}
