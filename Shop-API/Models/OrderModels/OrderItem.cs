using Shop_API.Models.ProductModels;
using Shop_API.Models.VariantModels;

namespace Shop_API.Models.OrderModels
{
    public class OrderItem
    {
        public int Id { get; set; }

        public int OrderId { get; set; }

        public Order Order { get; set; } = null!;

        public int? ProductVariantId { get; set; }

        public ProductVariant? ProductVariant { get; set; }

        public int ProductId { get; set; }

        public string ProductName { get; set; } = null!;

        public string Sku { get; set; } = null!;

        public string? VariantTitle { get; set; }

        public decimal UnitPrice { get; set; }

        public decimal DiscountAmount { get; set; }

        public int Quantity { get; set; }

        public decimal? UnitCost { get; set; }

        public bool IsDownloadable { get; set; }

        public int? DownloadLimit { get; set; }

        public int? DownloadExpiryDays { get; set; }
    }
}
