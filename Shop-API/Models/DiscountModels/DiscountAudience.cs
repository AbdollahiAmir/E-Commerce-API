using System.Text.Json.Serialization;

namespace Shop_API.Models.DiscountModels
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum DiscountAudience
    {
        AllCustomers = 0,
        SpecificUsers = 1
    }
}
