using System.ComponentModel.DataAnnotations;
using Shop_API.Models.OrderModels;

namespace Shop_API.DTOs.OrderDTOs
{
    public class CreateOrderDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "نشانی معتبر نیست.")]
        public int AddressId { get; set; }

        [Required(ErrorMessage = "مبلغ نهایی (expectedTotal) الزامی است.")]
        public decimal? ExpectedTotal { get; set; }

        [StringLength(32, ErrorMessage = "کد تخفیف معتبر نیست.")]
        public string? DiscountCode { get; set; }
    }
}
