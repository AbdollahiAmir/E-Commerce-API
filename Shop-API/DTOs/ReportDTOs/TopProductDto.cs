namespace Shop_API.DTOs.ReportDTOs
{
    public class TopProductDto
    {
        public int ProductId { get; set; }

        public string ProductName { get; set; } = null!;

        public int Quantity { get; set; }

        public decimal Revenue { get; set; }

        public decimal Profit { get; set; }
    }
}
