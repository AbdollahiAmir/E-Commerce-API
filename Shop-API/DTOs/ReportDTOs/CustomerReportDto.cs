namespace Shop_API.DTOs.ReportDTOs
{
    public class CustomerReportDto
    {
        public int Buyers { get; set; }

        public int NewCustomers { get; set; }

        public int ReturningCustomers { get; set; }

        public List<ChartItemDto> TopCustomers { get; set; } = [];

        public List<ChartItemDto> Provinces { get; set; } = [];

        public List<ChartItemDto> Cities { get; set; } = [];
    }
}
