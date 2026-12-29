using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.PageDTOs
{
    public class SavePageDto
    {
        [Required(ErrorMessage = "عنوان صفحه الزامی است.")]
        [StringLength(150)]
        public string Title { get; set; } = null!;
        [Required]
        [StringLength(100)]
        public string Slug { get; set; } = null!;
        [StringLength(200)]
        public string? MetaTitle { get; set; }
        [StringLength(320)]
        public string? MetaDescription { get; set; }
        [StringLength(500)]
        public string? MetaKeywords { get; set; }
        public Guid? OgImageMediaId { get; set; }
        [StringLength(100000)]
        public string? Content { get; set; }
        public bool IsActive { get; set; } = true;
        public bool ShowInHeader { get; set; }
        public bool ShowInFooter { get; set; }
        [Range(0, 1000)]
        public int MenuOrder { get; set; }
    }

    public class EditPageDto : SavePageDto
    {
    }

    public class PageStatusRequestDto
    {
        public bool IsActive { get; set; }
    }

    public class AdminPageListDto
    {
        public int Id { get; set; }
        public string Slug { get; set; } = null!;
        public string Title { get; set; } = null!;
        public string Type { get; set; } = null!;
        public string? SystemKey { get; set; }
        public bool IsActive { get; set; }
        public bool ShowInHeader { get; set; }
        public bool ShowInFooter { get; set; }
        public int MenuOrder { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public class AdminPageDto : AdminPageListDto
    {
        public string? Content { get; set; }
        public string? MetaTitle { get; set; }
        public string? MetaDescription { get; set; }
        public string? MetaKeywords { get; set; }
        public Guid? OgImageMediaId { get; set; }
        public string? OgImageUrl { get; set; }
    }

    public class PublicPageDto
    {
        public string Slug { get; set; } = null!;
        public string Title { get; set; } = null!;
        public string Type { get; set; } = null!;
        public string? SystemKey { get; set; }
        public string? Content { get; set; }
        public string? MetaTitle { get; set; }
        public string? MetaDescription { get; set; }
        public string? MetaKeywords { get; set; }
        public string? OgImageUrl { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class PublicPageResultDto
    {
        public PublicPageDto? Page { get; set; }
        public string ETag { get; set; } = null!;
        public bool NotModified { get; set; }
    }

    public class PageSlugDto
    {
        public string Slug { get; set; } = null!;
        public DateTime UpdatedAt { get; set; }
    }

    public class PageMenuItemDto
    {
        public string Slug { get; set; } = null!;
        public string Title { get; set; } = null!;
        public bool ShowInHeader { get; set; }
        public bool ShowInFooter { get; set; }
        public int MenuOrder { get; set; }
    }

    public class PageConfigDto
    {
        public IReadOnlyList<string> ReservedSlugs { get; set; } = [];
    }

    public class SubmitContactMessageDto
    {
        [Required, StringLength(100, MinimumLength = 2)]
        public string Name { get; set; } = null!;
        [StringLength(20)]
        public string? PhoneNumber { get; set; }
        [StringLength(150)]
        public string? Email { get; set; }
        [StringLength(150)]
        public string? Subject { get; set; }
        [Required, StringLength(2000, MinimumLength = 10)]
        public string Message { get; set; } = null!;
        [StringLength(200)]
        public string? Website { get; set; }
    }

    public class ContactMessageDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public string? PhoneNumber { get; set; }
        public string? Email { get; set; }
        public string? Subject { get; set; }
        public string Message { get; set; } = null!;
        public string? IpAddress { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsRead { get; set; }
        public DateTime? ReadAt { get; set; }
        public string? ReadByName { get; set; }
    }
}