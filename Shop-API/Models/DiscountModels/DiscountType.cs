using System.Text.Json.Serialization;

namespace Shop_API.Models.DiscountModels
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum DiscountType
    {
        Percentage = 0,
        FixedAmount = 1
    }
}
