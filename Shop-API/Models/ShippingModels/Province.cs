namespace Shop_API.Models.ShippingModels
{
    public class Province
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public bool IsActive { get; set; }

        public byte[] RowVersion { get; set; } = null!;

        public ICollection<City> Cities { get; set; } = new List<City>();
    }
}
