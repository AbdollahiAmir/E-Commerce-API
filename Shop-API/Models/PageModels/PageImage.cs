using Shop_API.Models.MediaModels;

namespace Shop_API.Models.PageModels
{
    public class PageImage
    {
        public int PageId { get; set; }

        public Page Page { get; set; } = null!;

        public Guid MediaId { get; set; }

        public Media Media { get; set; } = null!;
    }
}
