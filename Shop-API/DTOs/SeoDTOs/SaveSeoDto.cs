using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.SeoDTOs
{
    public class SaveSeoDto
    {
        [StringLength(200, ErrorMessage = "عنوان سئو نمی‌تواند بیشتر از ۲۰۰ کاراکتر باشد.")]
        public string? MetaTitle { get; set; }

        [StringLength(320, ErrorMessage = "توضیحات سئو نمی‌تواند بیشتر از ۳۲۰ کاراکتر باشد.")]
        public string? MetaDescription { get; set; }

        [StringLength(500, ErrorMessage = "آدرس canonical نمی‌تواند بیشتر از ۵۰۰ کاراکتر باشد.")]
        public string? CanonicalUrl { get; set; }

        public bool NoIndex { get; set; }

        public byte[]? RowVersion { get; set; }
    }
}
