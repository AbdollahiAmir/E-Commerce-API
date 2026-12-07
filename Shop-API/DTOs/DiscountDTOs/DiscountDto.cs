using System.ComponentModel.DataAnnotations;
using Shop_API.Models.DiscountModels;
using Shop_API.Models.OrderModels;

namespace Shop_API.DTOs.DiscountDTOs
{
    public class DiscountDto : DiscountListDto
    {
        public decimal? MaxDiscountAmount { get; set; }

        public decimal? MinItemsTotal { get; set; }

        public int? PerUserLimit { get; set; }

        public int? CreatedByUserId { get; set; }

        public string? CreatedByName { get; set; }

        public DateTime? UpdatedAt { get; set; }

        public List<DiscountProductDto> Products { get; set; } = [];

        public List<DiscountUserDto> Users { get; set; } = [];

        public byte[] RowVersion { get; set; } = null!;
    }
}
