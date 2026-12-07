using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.ShippingDTOs
{
    public class CityDto
    {
        public int Id { get; set; }

        public int ProvinceId { get; set; }

        public string ProvinceName { get; set; } = null!;

        public string Name { get; set; } = null!;

        public decimal ShippingCost { get; set; }

        public bool IsActive { get; set; }

        public byte[] RowVersion { get; set; } = null!;
    }
}
