using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.ShippingDTOs
{
    public class AddressDto
    {
        public int Id { get; set; }

        public int ProvinceId { get; set; }

        public string ProvinceName { get; set; } = null!;

        public int CityId { get; set; }

        public string CityName { get; set; } = null!;

        public decimal ShippingCost { get; set; }

        public bool IsDeliverable { get; set; }

        public string ReceiverName { get; set; } = null!;

        public string ReceiverPhone { get; set; } = null!;

        public string PostalCode { get; set; } = null!;

        public string Line { get; set; } = null!;

        public byte[] RowVersion { get; set; } = null!;
    }
}
