using System.Text.Json.Serialization;

namespace Shop_API.Models.ReturnModels
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ReturnStatus
    {
        Requested = 0,
        Approved = 1,
        Rejected = 2,
        Received = 3,
        Refunded = 4,
        Cancelled = 5
    }
}