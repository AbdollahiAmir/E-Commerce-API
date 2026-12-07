using System.ComponentModel.DataAnnotations;
using Shop_API.Models.BlogModels;

namespace Shop_API.DTOs.BlogDTOs
{
    public class PublicBlogCommentDto
    {
        public int Id { get; set; }

        public int? ParentId { get; set; }

        public string AuthorName { get; set; } = null!;

        public string Body { get; set; } = null!;

        public DateTime CreatedAt { get; set; }

        public List<PublicBlogCommentDto> Replies { get; set; } = [];
    }
}
