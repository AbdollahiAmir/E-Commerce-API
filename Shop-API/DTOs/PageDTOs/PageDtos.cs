using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace Shop_API.DTOs.PageDTOs
{
    public class SavePageDto
    {
        [Required(ErrorMessage = "عنوان صفحه الزامی است.")]
        [StringLength(150, ErrorMessage = "عنوان صفحه نباید بیشتر از ۱۵۰ نویسه باشد.")]
        public string Title { get; set; } = null!;

        [StringLength(100, ErrorMessage = "نشانی (Slug) نباید بیشتر از ۱۰۰ نویسه باشد.")]
        public string? Slug { get; set; }

        [StringLength(200, ErrorMessage = "عنوان سئو نباید بیشتر از ۲۰۰ نویسه باشد.")]
        public string? SeoTitle { get; set; }

        [StringLength(320, ErrorMessage = "توضیح سئو نباید بیشتر از ۳۲۰ نویسه باشد.")]
        public string? SeoDescription { get; set; }

        public Guid? OgImageMediaId { get; set; }

        public bool ShowInHeader { get; set; }

        public bool ShowInFooter { get; set; }

        [Range(0, 1000, ErrorMessage = "ترتیب منو باید بین ۰ تا ۱۰۰۰ باشد.")]
        public int MenuOrder { get; set; }

        public JsonElement Content { get; set; }
    }

    public class EditPageDto : SavePageDto
    {
        [Required(ErrorMessage = "نسخه‌ی رکورد (rowVersion) الزامی است.")]
        public byte[] RowVersion { get; set; } = null!;
    }

    public class PageStatusRequestDto
    {
        public byte[]? RowVersion { get; set; }
    }

    public class PageCapabilitiesDto
    {
        public string Editor { get; set; } = "richText";

        public bool CanEditContent { get; set; }

        public bool CanEditSeo { get; set; }

        public bool CanAddBlocks { get; set; }

        public bool CanDeleteBlocks { get; set; }

        public bool CanMoveBlocks { get; set; }

        public bool CanEditStyles { get; set; }

        public bool CanEditLayout { get; set; }

        public bool CanEditSlug { get; set; }

        public bool CanDelete { get; set; }

        public bool CanUnpublish { get; set; }
    }

    public class SaveLockedPageContentDto
    {
        [Required(ErrorMessage = "نسخه‌ی رکورد (rowVersion) الزامی است.")]
        public byte[] RowVersion { get; set; } = null!;

        [StringLength(200, ErrorMessage = "عنوان سئو نباید بیشتر از ۲۰۰ نویسه باشد.")]
        public string? SeoTitle { get; set; }

        [StringLength(320, ErrorMessage = "توضیح سئو نباید بیشتر از ۳۲۰ نویسه باشد.")]
        public string? SeoDescription { get; set; }

        public Guid? OgImageMediaId { get; set; }

        public JsonElement Content { get; set; }
    }

    public class AdminPageListDto
    {
        public string Kind { get; set; } = "builder";

        public PageCapabilitiesDto Capabilities { get; set; } = new();

        public int Id { get; set; }

        public string Slug { get; set; } = null!;

        public string Title { get; set; } = null!;

        public string Status { get; set; } = null!;

        public bool IsSystem { get; set; }

        public DateTime? PublishedAt { get; set; }

        public bool ShowInHeader { get; set; }

        public bool ShowInFooter { get; set; }

        public int MenuOrder { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }
    }

    public class AdminPageDto : AdminPageListDto
    {
        public string? SeoTitle { get; set; }

        public string? SeoDescription { get; set; }

        public Guid? OgImageMediaId { get; set; }

        public string? OgImageUrl { get; set; }

        public JsonElement Content { get; set; }

        public int? UpdatedByUserId { get; set; }

        public string? UpdatedByName { get; set; }

        public byte[] RowVersion { get; set; } = null!;
    }

    public class PublicPageDto
    {
        public string Slug { get; set; } = null!;

        public string Title { get; set; } = null!;

        public string? SeoTitle { get; set; }

        public string? SeoDescription { get; set; }

        public string? OgImageUrl { get; set; }

        public DateTime? PublishedAt { get; set; }

        public DateTime UpdatedAt { get; set; }

        public JsonElement Content { get; set; }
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

        public IReadOnlyList<string> BlockTypes { get; set; } = [];

        public IReadOnlyList<string> AllowedClasses { get; set; } = [];

        public IReadOnlyList<string> Palette { get; set; } = [];

        public IReadOnlyList<string> Icons { get; set; } = [];

        public IReadOnlyDictionary<string, IReadOnlyList<string>> StyleTokens { get; set; } = new Dictionary<string, IReadOnlyList<string>>();

        public int MinColumns { get; set; }

        public int MaxColumns { get; set; }

        public int MaxBlocksPerColumn { get; set; }

        public int MaxBlocksPerContainer { get; set; }

        public IReadOnlyList<string> LayoutBlockTypes { get; set; } = [];

        public IReadOnlyList<string> NestedBlockTypes { get; set; } = [];

        public int MaxLayoutDepth { get; set; }

        public int MaxChildren { get; set; }

        public int MaxColumnSpan { get; set; }

        public int MaxBlocks { get; set; }

        public int MaxContentBytes { get; set; }
    }

    public class SubmitContactMessageDto
    {
        [Required(ErrorMessage = "نام الزامی است.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "نام باید بین ۲ تا ۱۰۰ نویسه باشد.")]
        public string Name { get; set; } = null!;

        [StringLength(20, ErrorMessage = "شماره تماس معتبر نیست.")]
        public string? PhoneNumber { get; set; }

        [StringLength(150, ErrorMessage = "ایمیل نباید بیشتر از ۱۵۰ نویسه باشد.")]
        public string? Email { get; set; }

        [StringLength(150, ErrorMessage = "موضوع نباید بیشتر از ۱۵۰ نویسه باشد.")]
        public string? Subject { get; set; }

        [Required(ErrorMessage = "متن پیام الزامی است.")]
        [StringLength(2000, MinimumLength = 10, ErrorMessage = "متن پیام باید بین ۱۰ تا ۲۰۰۰ نویسه باشد.")]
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
