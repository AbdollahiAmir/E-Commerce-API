using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.VariantDTOs
{
    public class AdjustStockDto
    {
        [Range(-1000000, 1000000, ErrorMessage = "مقدار تغییر موجودی باید بین منفی یک میلیون و یک میلیون باشد.")]
        public int Delta { get; set; }
    }
}
