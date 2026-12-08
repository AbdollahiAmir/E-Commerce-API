namespace Shop_API.DTOs.ReportDTOs
{
    public class SalesPointDto
    {
        public DateOnly Start { get; set; }

        public string Label { get; set; } = null!;

        public int Orders { get; set; }

        public int ItemsSold { get; set; }

        public decimal Sales { get; set; }

        public decimal Refunds { get; set; }

        public decimal Discounts { get; set; }

        public decimal Shipping { get; set; }

        public decimal GrossProfit { get; set; }
    }
}
