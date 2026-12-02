using System.Text.Json.Serialization;

namespace Shop_API.Models.BlogModels
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum BlogPostStatus
    {
        Draft = 0,
        Published = 1
    }
}
