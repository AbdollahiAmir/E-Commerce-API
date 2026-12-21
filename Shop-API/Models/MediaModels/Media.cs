using Shop_API.Models.BlogModels;
using Shop_API.Models.BrandModels;
using Shop_API.Models.CategoryModels;
using Shop_API.Models.ProductModels;
using Shop_API.Models.SettingModels;
using Shop_API.Models.SiteModels;
using Shop_API.Models.VariantModels;

namespace Shop_API.Models.MediaModels
{
    public class Media
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public string StorageKey { get; set; } = null!;

        public string OriginalFileName { get; set; } = null!;

        public string ContentType { get; set; } = null!;

        public long Size { get; set; }

        public int? Width { get; set; }

        public int? Height { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public bool IsUploading { get; set; }

        public DateTime? UploadStartedAt { get; set; }

        public bool IsDeleting { get; set; }

        public DateTime? DeletionRequestedAt { get; set; }

        public byte[] RowVersion { get; set; } = null!;

        public ICollection<Brand> BrandLogos { get; set; } = new List<Brand>();

        public ICollection<Category> CategoryImages { get; set; } = new List<Category>();

        public ICollection<ProductVariantImage> ProductVariantImages { get; set; } = new List<ProductVariantImage>();

        public ICollection<ProductImage> ProductImages { get; set; } = new List<ProductImage>();

        public ICollection<BlogPost> BlogCovers { get; set; } = new List<BlogPost>();

        public ICollection<BlogPostImage> BlogPostImages { get; set; } = new List<BlogPostImage>();

        public ICollection<Shop_API.Models.PageModels.PageImage> PageImages { get; set; } = new List<Shop_API.Models.PageModels.PageImage>();

        public ICollection<Shop_API.Models.PageModels.StaticPageSlot> StaticPageSlots { get; set; } = new List<Shop_API.Models.PageModels.StaticPageSlot>();

        public ICollection<SiteAppearance> SiteLogos { get; set; } = new List<SiteAppearance>();

        public ICollection<SiteAppearance> SiteFavicons { get; set; } = new List<SiteAppearance>();
    }
}