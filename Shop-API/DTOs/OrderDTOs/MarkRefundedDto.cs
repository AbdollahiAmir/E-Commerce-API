using System.ComponentModel.DataAnnotations;
using Shop_API.Models.OrderModels;

namespace Shop_API.DTOs.OrderDTOs
{
    public class MarkRefundedDto
    {
        [Required(ErrorMessage = "شماره پیگیری بازگشت وجه الزامی است.")]
        [StringLength(100, ErrorMessage = "شماره پیگیری نباید بیشتر از ۱۰۰ کاراکتر باشد.")]
        public string Reference { get; set; } = null!;
    }
}
