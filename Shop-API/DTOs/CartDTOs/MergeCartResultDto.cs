using System.ComponentModel.DataAnnotations;

namespace Shop_API.DTOs.CartDTOs
{
    public class MergeCartResultDto
    {
        public CartDto Cart { get; set; } = null!;

        public List<int> SkippedVariantIds { get; set; } = [];

        public List<int> ReducedVariantIds { get; set; } = [];
    }
}
