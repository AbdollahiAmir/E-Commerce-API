namespace Shop_API.DTOs.AnalyticsDTOs
{
    public class PageViewPointDto
    {
        public DateOnly Date { get; set; }

        public long Views { get; set; }
    }

    public class PageViewTrendDto
    {
        public DateOnly From { get; set; }

        public DateOnly To { get; set; }

        public long Total { get; set; }

        public List<PageViewPointDto> Points { get; set; } = [];
    }

    public class PageViewItemDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = null!;

        public string Slug { get; set; } = null!;

        public long Views { get; set; }
    }
}
