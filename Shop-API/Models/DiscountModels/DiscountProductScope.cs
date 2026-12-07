using System.Text.Json.Serialization;

namespace Shop_API.Models.DiscountModels
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum DiscountProductScope
    {
        AllProducts = 0,
        SelectedProducts = 1
    }
}
