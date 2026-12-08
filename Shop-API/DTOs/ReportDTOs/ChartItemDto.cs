namespace Shop_API.DTOs.ReportDTOs
{
    public class ChartItemDto
    {
        public string Key { get; set; } = null!;

        public string Label { get; set; } = null!;

        public int Count { get; set; }

        public decimal Value { get; set; }
    }
}
