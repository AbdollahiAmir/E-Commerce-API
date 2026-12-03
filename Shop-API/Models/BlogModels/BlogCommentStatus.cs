using System.Text.Json.Serialization;

namespace Shop_API.Models.BlogModels
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum BlogCommentStatus
    {
        Pending = 0,
        Approved = 1,
        Rejected = 2
    }
}
