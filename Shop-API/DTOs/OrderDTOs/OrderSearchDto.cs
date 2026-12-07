using System.ComponentModel.DataAnnotations;
using Shop_API.Models.OrderModels;

namespace Shop_API.DTOs.OrderDTOs
{
    public class OrderSearchDto
    {
        public int? OrderId { get; set; }

        [StringLength(20, ErrorMessage = "شماره موبایل معتبر نیست.")]
        public string? ReceiverPhone { get; set; }

        [StringLength(100, ErrorMessage = "کد رهگیری نباید بیشتر از ۱۰۰ کاراکتر باشد.")]
        public string? TrackingCode { get; set; }

        public DateTimeOffset? From { get; set; }

        public DateTimeOffset? To { get; set; }
    }
}
