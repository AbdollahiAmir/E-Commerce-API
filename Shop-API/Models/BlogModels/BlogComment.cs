namespace Shop_API.Models.BlogModels
{
    public class BlogComment
    {
        public int Id { get; set; }

        public int BlogPostId { get; set; }

        public BlogPost BlogPost { get; set; } = null!;

        public int? ParentId { get; set; }

        public int? UserId { get; set; }

        public string Body { get; set; } = null!;

        public BlogCommentStatus Status { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public int? ModeratedByUserId { get; set; }

        public DateTime? ModeratedAt { get; set; }
    }
}
