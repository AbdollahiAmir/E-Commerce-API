namespace Shop_API.Models.DiscountModels
{
    public class DiscountCategory
    {
        public int DiscountId { get; set; }

        public Discount Discount { get; set; } = null!;

        public int CategoryId { get; set; }
    }
}
