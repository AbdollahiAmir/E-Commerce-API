using System.ComponentModel.DataAnnotations;
using Shop_API.Models.DiscountModels;
using Shop_API.Models.OrderModels;

namespace Shop_API.DTOs.DiscountDTOs
{
    public class DiscountListDto
    {
        public int Id { get; set; }

        public string Code { get; set; } = null!;

        public string? Description { get; set; }

        public DiscountType Type { get; set; }

        public decimal Value { get; set; }

        public DiscountAudience Audience { get; set; }

        public DiscountProductScope ProductScope { get; set; }

        public bool IsActive { get; set; }

        public DateTime? StartsAt { get; set; }

        public DateTime? EndsAt { get; set; }

        public int UsedCount { get; set; }

        public int? TotalUsageLimit { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
