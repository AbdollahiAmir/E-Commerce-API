using System.ComponentModel.DataAnnotations;

namespace Shop_API.Options
{
    public class OrderOptions
    {
        public const string SectionName = "Orders";

        [Range(5, 1440)]
        public int PaymentWindowMinutes { get; set; } = 15;

        [Range(1, 20)]
        public int MaxPendingOrdersPerUser { get; set; } = 3;
    }
}
