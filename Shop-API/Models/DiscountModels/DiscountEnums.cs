using System.Text.Json.Serialization;

namespace Shop_API.Models.DiscountModels
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum DiscountType
    {
        Percentage = 0,
        FixedAmount = 1
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum DiscountAudience
    {
        AllCustomers = 0,
        SpecificUsers = 1
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum DiscountProductScope
    {
        AllProducts = 0,
        SelectedProducts = 1
    }
}
