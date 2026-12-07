using System.ComponentModel.DataAnnotations;
using Shop_API.Models.OrderModels;

namespace Shop_API.DTOs.ReturnDTOs
{
    public class CreateReturnDto
    {
        [Required(ErrorMessage = "دلیل مرجوعی الزامی است.")]
        [StringLength(500, MinimumLength = 5, ErrorMessage = "دلیل مرجوعی باید بین ۵ تا ۵۰۰ کاراکتر باشد.")]
        public string Reason { get; set; } = null!;

        [Required(ErrorMessage = "اقلام مرجوعی الزامی است.")]
        [MinLength(1, ErrorMessage = "حداقل یک قلم را انتخاب کنید.")]
        [MaxLength(50, ErrorMessage = "تعداد اقلام مرجوعی بیش از حد مجاز است.")]
        public List<CreateReturnItemDto> Items { get; set; } = null!;
    }
}
