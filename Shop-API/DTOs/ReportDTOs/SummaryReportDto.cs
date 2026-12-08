namespace Shop_API.DTOs.ReportDTOs
{
    public class SummaryReportDto
    {
        public DateOnly From { get; set; }

        public DateOnly To { get; set; }

        public SummaryValuesDto Current { get; set; } = null!;

        public SummaryValuesDto Previous { get; set; } = null!;
    }

    public class SummaryValuesDto
    {
        public decimal Sales { get; set; }

        public decimal Refunds { get; set; }

        public decimal NetSales { get; set; }

        public int Orders { get; set; }

        public decimal AverageOrderValue { get; set; }

        public int ItemsSold { get; set; }

        public decimal Discounts { get; set; }

        public decimal Shipping { get; set; }

        public decimal GrossProfit { get; set; }

        public decimal CostCoveragePercent { get; set; }

        public int NewCustomers { get; set; }
    }
}
