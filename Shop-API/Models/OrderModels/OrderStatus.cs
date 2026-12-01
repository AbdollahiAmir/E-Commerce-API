using System.Text.Json.Serialization;

namespace Shop_API.Models.OrderModels
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum OrderStatus
    {
        PendingPayment = 0,
        Paid = 1,
        Processing = 2,
        Shipped = 3,
        Delivered = 4,
        Cancelled = 5,
        Expired = 6
    }
}
