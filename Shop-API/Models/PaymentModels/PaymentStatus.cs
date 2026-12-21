using System.Text.Json.Serialization;

namespace Shop_API.Models.PaymentModels
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum PaymentStatus
    {
        Pending = 0,
        Succeeded = 1,
        Failed = 2,
        RefundRequired = 3,
        Refunded = 4
    }
}
