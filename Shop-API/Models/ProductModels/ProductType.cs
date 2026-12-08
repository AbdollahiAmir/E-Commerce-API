using System.Text.Json.Serialization;

namespace Shop_API.Models.ProductModels
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ProductType
    {
        Variable = 0,
        Simple = 1,
        Downloadable = 2
    }
}
