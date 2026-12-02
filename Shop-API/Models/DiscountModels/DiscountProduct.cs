namespace Shop_API.Models.DiscountModels
{
    public class DiscountProduct
    {
        public int DiscountId { get; set; }

        public Discount Discount { get; set; } = null!;

        public int ProductId { get; set; }
    }
}
