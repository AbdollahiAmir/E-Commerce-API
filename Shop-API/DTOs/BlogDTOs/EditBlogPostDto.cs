using System.ComponentModel.DataAnnotations;
using Shop_API.Models.BlogModels;

namespace Shop_API.DTOs.BlogDTOs
{
    public class EditBlogPostDto : SaveBlogPostDto
    {
        [Required(ErrorMessage = "نسخه‌ی رکورد (rowVersion) الزامی است.")]
        public byte[] RowVersion { get; set; } = null!;
    }
}
