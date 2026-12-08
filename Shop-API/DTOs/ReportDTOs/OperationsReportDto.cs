namespace Shop_API.DTOs.ReportDTOs
{
    public class OperationsReportDto
    {
        public List<ChartItemDto> OrderStatuses { get; set; } = [];

        public List<ChartItemDto> PaymentStatuses { get; set; } = [];

        public decimal PaymentSuccessPercent { get; set; }

        public int PendingRefunds { get; set; }

        public List<ChartItemDto> ReturnStatuses { get; set; } = [];

        public List<ChartItemDto> MostReturnedProducts { get; set; } = [];
    }
}
