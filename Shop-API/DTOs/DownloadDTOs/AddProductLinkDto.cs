using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.DownloadDTOs
{
    public class AddProductLinkDto
    {
        [Required(ErrorMessage = "عنوان فایل الزامی است.")]
        [StringLength(200, ErrorMessage = "عنوان فایل نباید بیشتر از ۲۰۰ کاراکتر باشد.")]
        public string Title { get; set; } = null!;

        [Required(ErrorMessage = "نشانی فایل الزامی است.")]
        [StringLength(2000, ErrorMessage = "نشانی فایل بیش از حد طولانی است.")]
        public string Url { get; set; } = null!;
    }
}
