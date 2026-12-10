namespace Shop_API.Models.DiscountModels
{
    public class Discount
    {
        public int Id { get; set; }

        public string Code { get; set; } = null!;

        public string? Description { get; set; }

        public DiscountType Type { get; set; }

        public decimal Value { get; set; }

        public decimal? MaxDiscountAmount { get; set; }

        public decimal? MinItemsTotal { get; set; }

        public DateTime? StartsAt { get; set; }

        public DateTime? EndsAt { get; set; }

        public int? TotalUsageLimit { get; set; }

        public int? PerUserLimit { get; set; }

        public DiscountAudience Audience { get; set; }

        public DiscountProductScope ProductScope { get; set; }

        public bool IsActive { get; set; } = true;

        public int? CreatedByUserId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public byte[] RowVersion { get; set; } = null!;

        public ICollection<DiscountProduct> Products { get; set; } = new List<DiscountProduct>();

        public ICollection<DiscountCategory> Categories { get; set; } = new List<DiscountCategory>();

        public ICollection<DiscountBrand> Brands { get; set; } = new List<DiscountBrand>();

        public ICollection<DiscountUser> Users { get; set; } = new List<DiscountUser>();
    }
}
