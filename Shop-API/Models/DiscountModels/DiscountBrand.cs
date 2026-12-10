namespace Shop_API.Models.DiscountModels
{
    public class DiscountBrand
    {
        public int DiscountId { get; set; }

        public Discount Discount { get; set; } = null!;

        public int BrandId { get; set; }
    }
}
