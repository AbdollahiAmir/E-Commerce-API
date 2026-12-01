namespace Shop_API.Models.ShippingModels
{
    public class Address
    {
        public int Id { get; set; }

        public int UserId { get; set; }

        public int CityId { get; set; }

        public City City { get; set; } = null!;

        public string ReceiverName { get; set; } = null!;

        public string ReceiverPhone { get; set; } = null!;

        public string PostalCode { get; set; } = null!;

        public string Line { get; set; } = null!;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public byte[] RowVersion { get; set; } = null!;
    }
}
