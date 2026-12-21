using Shop_API.Models.OrderModels;
using Shop_API.Models.ProductModels;

namespace Shop_API.Models.DownloadModels
{
    public class DownloadRecord
    {
        public int Id { get; set; }

        public int OrderItemId { get; set; }

        public OrderItem OrderItem { get; set; } = null!;

        public int ProductFileId { get; set; }

        public ProductFile ProductFile { get; set; } = null!;

        public int Count { get; set; }

        public DateTime LastDownloadedAt { get; set; }
    }
}
