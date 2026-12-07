using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.BlogDTOs
{
    public class EditBlogPostDto : SaveBlogPostDto
    {
        [Required(ErrorMessage = "نسخه‌ی رکورد (rowVersion) الزامی است.")]
        public byte[] RowVersion { get; set; } = null!;
    }
}
