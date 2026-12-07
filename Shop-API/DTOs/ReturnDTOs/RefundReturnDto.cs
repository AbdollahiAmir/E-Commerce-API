using System.ComponentModel.DataAnnotations;
using Shop_API.Models.OrderModels;

namespace Shop_API.DTOs.ReturnDTOs
{
    public class RefundReturnDto
    {
        [Required(ErrorMessage = "مبلغ بازگشتی الزامی است.")]
        public decimal? Amount { get; set; }

        [Required(ErrorMessage = "شماره پیگیری بازگشت وجه الزامی است.")]
        [StringLength(100, ErrorMessage = "شماره پیگیری نباید بیشتر از ۱۰۰ کاراکتر باشد.")]
        public string Reference { get; set; } = null!;

        [Required(ErrorMessage = "نسخه‌ی رکورد (rowVersion) الزامی است.")]
        public byte[] RowVersion { get; set; } = null!;
    }
}
