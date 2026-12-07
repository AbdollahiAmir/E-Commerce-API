using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.BlogDTOs
{
    public class EditBlogCategoryDto : SaveBlogCategoryDto
    {
        [Required(ErrorMessage = "نسخه‌ی رکورد (rowVersion) الزامی است.")]
        public byte[] RowVersion { get; set; } = null!;
    }
}
