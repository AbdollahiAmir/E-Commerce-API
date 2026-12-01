using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.CartDTOs
{
    public class CartDto
    {
        public List<CartItemDto> Items { get; set; } = [];

        public decimal ItemsTotal { get; set; }

        public bool CanCheckout { get; set; }
    }

    public class CartItemDto
    {
        public int VariantId { get; set; }

        public int ProductId { get; set; }

        public string ProductName { get; set; } = null!;

        public string Sku { get; set; } = null!;

        public string? VariantTitle { get; set; }

        public Guid? ImageMediaId { get; set; }

        public decimal UnitPrice { get; set; }

        public int Quantity { get; set; }

        public decimal LineTotal { get; set; }

        public int AvailableQuantity { get; set; }

        public bool IsAvailable { get; set; }
    }

    public class SetCartItemDto
    {
        [Range(1, 100, ErrorMessage = "تعداد باید بین ۱ تا ۱۰۰ باشد.")]
        public int Quantity { get; set; }
    }

    public class MergeCartDto
    {
        [Required(ErrorMessage = "فهرست اقلام الزامی است.")]
        [MaxLength(50, ErrorMessage = "سبد خرید حداکثر ۵۰ قلم دارد.")]
        public List<MergeCartItemDto> Items { get; set; } = null!;
    }

    public class MergeCartItemDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "شناسه‌ی نوع محصول معتبر نیست.")]
        public int VariantId { get; set; }

        [Range(1, 100, ErrorMessage = "تعداد باید بین ۱ تا ۱۰۰ باشد.")]
        public int Quantity { get; set; }
    }

    public class MergeCartResultDto
    {
        public CartDto Cart { get; set; } = null!;

        public List<int> SkippedVariantIds { get; set; } = [];

        public List<int> ReducedVariantIds { get; set; } = [];
    }
}
