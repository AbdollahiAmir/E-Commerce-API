namespace Shop_API.Models.AnalyticsModels
{
    public class PageViewStat
    {
        public long Id { get; set; }

        public DateOnly Date { get; set; }

        public PageType Type { get; set; }

        public int TargetId { get; set; }

        public long Views { get; set; }
    }
}
