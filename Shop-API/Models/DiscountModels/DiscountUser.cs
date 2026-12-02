namespace Shop_API.Models.DiscountModels
{
    public class DiscountUser
    {
        public int DiscountId { get; set; }

        public Discount Discount { get; set; } = null!;

        public int UserId { get; set; }
    }
}
