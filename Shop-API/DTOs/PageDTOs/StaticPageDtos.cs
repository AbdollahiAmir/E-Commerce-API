using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.PageDTOs
{
    public class StaticSlotDto
    {
        public string Key { get; set; } = null!;

        public string Type { get; set; } = null!;

        public string? Text { get; set; }

        public string? Url { get; set; }

        public Guid? MediaId { get; set; }

        public string? ImageUrl { get; set; }

        public string? Alt { get; set; }
    }

    public class StaticPageContentDto
    {
        public string PageKey { get; set; } = null!;

        public List<StaticSlotDto> Slots { get; set; } = [];

        public DateTime? UpdatedAt { get; set; }
    }

    public class SaveStaticSlotDto
    {
        [Required(ErrorMessage = "کلید بخش الزامی است.")]
        public string Key { get; set; } = null!;

        public string? Type { get; set; }

        public string? Text { get; set; }

        public string? Url { get; set; }

        public Guid? MediaId { get; set; }

        public string? Alt { get; set; }
    }

    public class SaveStaticPageContentDto
    {
        [Required(ErrorMessage = "فهرست بخش‌ها الزامی است.")]
        [MaxLength(100, ErrorMessage = "حداکثر ۱۰۰ بخش مجاز است.")]
        public List<SaveStaticSlotDto> Slots { get; set; } = [];
    }

    public class PublicStaticPageResultDto
    {
        public StaticPageContentDto? Content { get; set; }

        public string ETag { get; set; } = null!;

        public bool NotModified { get; set; }
    }
}
