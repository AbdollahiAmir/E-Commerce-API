namespace Shop_API.Models.ShippingModels
{
    public class City
    {
        public int Id { get; set; }

        public int ProvinceId { get; set; }

        public Province Province { get; set; } = null!;

        public string Name { get; set; } = string.Empty;

        public decimal ShippingCost { get; set; }

        public bool IsActive { get; set; }

        public byte[] RowVersion { get; set; } = null!;
    }
}
