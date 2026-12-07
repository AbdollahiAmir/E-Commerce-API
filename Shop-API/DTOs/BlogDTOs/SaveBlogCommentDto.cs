using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.BlogDTOs
{
    public class SaveBlogCommentDto
    {
        [Required(ErrorMessage = "متن نظر الزامی است.")]
        [StringLength(2000, MinimumLength = 2, ErrorMessage = "متن نظر باید بین ۲ تا ۲۰۰۰ کاراکتر باشد.")]
        public string Body { get; set; } = null!;

        public int? ParentId { get; set; }
    }
}
