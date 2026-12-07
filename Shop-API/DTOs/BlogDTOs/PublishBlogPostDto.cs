using System.ComponentModel.DataAnnotations;
using Shop_API.Models.BlogModels;

namespace Shop_API.DTOs.BlogDTOs
{
    public class PublishBlogPostDto
    {
        public DateTimeOffset? PublishAt { get; set; }
    }
}
