using System.ComponentModel.DataAnnotations;
using Shop_API.Models.OrderModels;

namespace Shop_API.DTOs.ReturnDTOs
{
    public class CloseReturnDto
    {
        [Required(ErrorMessage = "دلیل بستن درخواست الزامی است.")]
        [StringLength(500, ErrorMessage = "توضیح نباید بیشتر از ۵۰۰ کاراکتر باشد.")]
        public string Note { get; set; } = null!;

        [Required(ErrorMessage = "نسخه‌ی رکورد (rowVersion) الزامی است.")]
        public byte[] RowVersion { get; set; } = null!;
    }
}
