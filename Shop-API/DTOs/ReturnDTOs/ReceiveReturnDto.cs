using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.ReturnDTOs
{
    public class ReceiveReturnDto
    {
        public List<int> RestockOrderItemIds { get; set; } = [];

        [Required(ErrorMessage = "نسخه‌ی رکورد (rowVersion) الزامی است.")]
        public byte[] RowVersion { get; set; } = null!;
    }
}
