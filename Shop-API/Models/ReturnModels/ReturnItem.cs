using Shop_API.Models.OrderModels;

namespace Shop_API.Models.ReturnModels
{
    public class ReturnItem
    {
        public int Id { get; set; }

        public int ReturnRequestId { get; set; }

        public ReturnRequest ReturnRequest { get; set; } = null!;

        public int OrderItemId { get; set; }

        public OrderItem OrderItem { get; set; } = null!;

        public int Quantity { get; set; }

        public bool Restocked { get; set; }
    }
}