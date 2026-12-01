namespace Shop_API.Models.OrderModels
{
    public class OrderStatusHistory
    {
        public int Id { get; set; }

        public int OrderId { get; set; }

        public OrderStatus? FromStatus { get; set; }

        public OrderStatus ToStatus { get; set; }

        public int? ChangedByUserId { get; set; }

        public string? Note { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}