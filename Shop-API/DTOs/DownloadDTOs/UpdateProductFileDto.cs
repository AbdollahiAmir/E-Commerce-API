using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.DownloadDTOs
{
    public class UpdateProductFileDto
    {
        [StringLength(200, ErrorMessage = "عنوان فایل نباید بیشتر از ۲۰۰ کاراکتر باشد.")]
        public string? Title { get; set; }

        [StringLength(2000, ErrorMessage = "نشانی فایل بیش از حد طولانی است.")]
        public string? Url { get; set; }
    }
}
