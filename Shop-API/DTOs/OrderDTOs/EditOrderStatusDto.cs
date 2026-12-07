using Shop_API.Models.OrderModels;
using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.OrderDTOs
{
    public class EditOrderStatusDto
    {
        [Required(ErrorMessage = "وضعیت الزامی است.")]
        [EnumDataType(typeof(OrderStatus), ErrorMessage = "وضعیت معتبر نیست.")]
        public OrderStatus? Status { get; set; }

        [StringLength(100, ErrorMessage = "کد رهگیری نباید بیشتر از ۱۰۰ کاراکتر باشد.")]
        public string? TrackingCode { get; set; }

        [StringLength(500, ErrorMessage = "توضیح نباید بیشتر از ۵۰۰ کاراکتر باشد.")]
        public string? Note { get; set; }

        [Required(ErrorMessage = "نسخه‌ی رکورد (rowVersion) الزامی است.")]
        public byte[] RowVersion { get; set; } = null!;
    }
}
