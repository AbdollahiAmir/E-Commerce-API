using System.ComponentModel.DataAnnotations;
using Shop_API.Models.BlogModels;

namespace Shop_API.DTOs.BlogDTOs
{
    public class BlogCommentCreatedDto
    {
        public int Id { get; set; }

        public BlogCommentStatus Status { get; set; }
    }
}
