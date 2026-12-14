using System.Text.Json.Serialization;

namespace Shop_API.DTOs.PageDTOs
{
    public enum ButtonVariant { Primary, Secondary, Outline }

    public enum BlockAlign { Start, Center, End }

    public enum ImageSide { Start, End }

    public enum SpacerSize { Small, Medium, Large }

    public enum DividerStyle { Line, Dotted }

    public enum VideoProvider { Aparat, Youtube }

    public enum ProductListMode { Featured, Category, Latest }

    public enum CategoryListMode { Roots, Featured }

    public enum BlogPostListMode { Latest, Featured, Category }

    public class PageDocument
    {
        public int Version { get; set; } = 1;

        public PageSettings? Settings { get; set; }

        public List<PageBlock> Blocks { get; set; } = [];
    }

    public class PageSettings
    {
        public string? ContentWidth { get; set; }

        public string? Background { get; set; }
    }

    public class SpacingBox
    {
        public string? Top { get; set; }

        public string? Bottom { get; set; }

        public string? Start { get; set; }

        public string? End { get; set; }
    }

    public class BackgroundImageRef
    {
        public Guid MediaId { get; set; }

        public string? Url { get; set; }
    }

    public class BlockStyle
    {
        public string? TextColor { get; set; }

        public string? Background { get; set; }

        public BackgroundImageRef? BackgroundImage { get; set; }

        public string? BackgroundOverlay { get; set; }

        public SpacingBox? Padding { get; set; }

        public SpacingBox? Margin { get; set; }

        public string? BorderWidth { get; set; }

        public string? BorderColor { get; set; }

        public string? BorderStyle { get; set; }

        public string? Radius { get; set; }

        public string? Shadow { get; set; }

        public string? TextAlign { get; set; }

        public string? MaxWidth { get; set; }

        public string? Width { get; set; }

        public string? Height { get; set; }

        public string? MinWidth { get; set; }

        public string? MinHeight { get; set; }

        public string? MaxHeight { get; set; }

        public string? FlexBasis { get; set; }

        public double? FlexGrow { get; set; }

        public double? FlexShrink { get; set; }

        public string? AlignSelf { get; set; }

        public int? Order { get; set; }
    }

    public class LayoutSettings
    {
        public string? Direction { get; set; }

        public string? Wrap { get; set; }

        public string? JustifyContent { get; set; }

        public string? AlignItems { get; set; }

        public string? AlignContent { get; set; }

        public string? Gap { get; set; }

        public string? RowGap { get; set; }

        public string? ColumnGap { get; set; }
    }

    public class DeviceOverride
    {
        public bool? Hidden { get; set; }

        public BlockStyle? Style { get; set; }

        public LayoutSettings? Layout { get; set; }
    }

    public class ResponsiveSettings
    {
        public DeviceOverride? Mobile { get; set; }

        public DeviceOverride? Tablet { get; set; }

        public DeviceOverride? Desktop { get; set; }
    }

    [JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
    [JsonDerivedType(typeof(HeroBlock), "hero")]
    [JsonDerivedType(typeof(RichTextBlock), "richText")]
    [JsonDerivedType(typeof(ImageBlock), "image")]
    [JsonDerivedType(typeof(ImageTextBlock), "imageText")]
    [JsonDerivedType(typeof(CtaBlock), "cta")]
    [JsonDerivedType(typeof(ContactInfoBlock), "contactInfo")]
    [JsonDerivedType(typeof(ContactFormBlock), "contactForm")]
    [JsonDerivedType(typeof(FaqBlock), "faq")]
    [JsonDerivedType(typeof(ColumnsBlock), "columns")]
    [JsonDerivedType(typeof(ContainerBlock), "container")]
    [JsonDerivedType(typeof(GalleryBlock), "gallery")]
    [JsonDerivedType(typeof(FeaturesBlock), "features")]
    [JsonDerivedType(typeof(MapBlock), "map")]
    [JsonDerivedType(typeof(VideoEmbedBlock), "videoEmbed")]
    [JsonDerivedType(typeof(ProductListBlock), "productList")]
    [JsonDerivedType(typeof(CategoryListBlock), "categoryList")]
    [JsonDerivedType(typeof(BlogPostListBlock), "blogPostList")]
    [JsonDerivedType(typeof(DividerBlock), "divider")]
    [JsonDerivedType(typeof(SpacerBlock), "spacer")]
    public abstract class PageBlock
    {
        public string Id { get; set; } = string.Empty;

        public BlockStyle? Style { get; set; }

        public ResponsiveSettings? Responsive { get; set; }
    }

    public class ImageRef
    {
        public Guid MediaId { get; set; }

        public string? Alt { get; set; }

        public string? Url { get; set; }
    }

    public class ButtonProps
    {
        public string? Label { get; set; }

        public string? Url { get; set; }

        public ButtonVariant Variant { get; set; } = ButtonVariant.Primary;
    }

    public class HeroProps
    {
        public string? Title { get; set; }

        public string? Subtitle { get; set; }

        public ButtonProps? Button { get; set; }

        public ImageRef? Image { get; set; }

        public BlockAlign Align { get; set; } = BlockAlign.Center;
    }

    public class HeroBlock : PageBlock { public HeroProps Props { get; set; } = new(); }

    public class RichTextProps
    {
        public string? Html { get; set; }
    }

    public class RichTextBlock : PageBlock { public RichTextProps Props { get; set; } = new(); }

    public class ImageProps
    {
        public ImageRef? Image { get; set; }

        public string? Caption { get; set; }

        public string? LinkUrl { get; set; }
    }

    public class ImageBlock : PageBlock { public ImageProps Props { get; set; } = new(); }

    public class ImageTextProps
    {
        public ImageRef? Image { get; set; }

        public ImageSide ImageSide { get; set; } = ImageSide.Start;

        public string? Html { get; set; }

        public ButtonProps? Button { get; set; }
    }

    public class ImageTextBlock : PageBlock { public ImageTextProps Props { get; set; } = new(); }

    public class CtaProps
    {
        public string? Title { get; set; }

        public string? Text { get; set; }

        public ButtonProps? Button { get; set; }

        public string Background { get; set; } = "primary";
    }

    public class CtaBlock : PageBlock { public CtaProps Props { get; set; } = new(); }

    public class ContactInfoProps
    {
        public string? Title { get; set; }

        public string? Address { get; set; }

        public List<string> Phones { get; set; } = [];

        public string? Email { get; set; }

        public string? WorkingHours { get; set; }
    }

    public class ContactInfoBlock : PageBlock { public ContactInfoProps Props { get; set; } = new(); }

    public class ContactFormProps
    {
        public string? Title { get; set; }

        public string? Description { get; set; }

        public string? SubmitLabel { get; set; }

        public string? SuccessMessage { get; set; }

        public bool ShowPhone { get; set; } = true;

        public bool ShowSubject { get; set; } = true;
    }

    public class ContactFormBlock : PageBlock { public ContactFormProps Props { get; set; } = new(); }

    public class FaqItem
    {
        public string? Question { get; set; }

        public string? Answer { get; set; }
    }

    public class FaqProps
    {
        public string? Title { get; set; }

        public List<FaqItem> Items { get; set; } = [];
    }

    public class FaqBlock : PageBlock { public FaqProps Props { get; set; } = new(); }

    public class ColumnItem
    {
        public List<PageBlock> Blocks { get; set; } = [];

        public int? Span { get; set; }

        public int? TabletSpan { get; set; }

        public int? MobileSpan { get; set; }

        public BlockStyle? Style { get; set; }
    }

    public class ColumnsProps
    {
        public List<ColumnItem> Columns { get; set; } = [];

        public string? Gap { get; set; }

        public string? MaxWidth { get; set; }

        public string? StackOn { get; set; }

        public string? VerticalAlign { get; set; }
    }

    public class ContainerProps
    {
        public List<PageBlock> Blocks { get; set; } = [];

        public string? MaxWidth { get; set; }

        public string? Gap { get; set; }

        public string? Direction { get; set; }

        public string? Wrap { get; set; }

        public string? JustifyContent { get; set; }

        public string? AlignItems { get; set; }

        public string? AlignContent { get; set; }

        public string? RowGap { get; set; }

        public string? ColumnGap { get; set; }

        public string? MinHeight { get; set; }
    }

    public class ContainerBlock : PageBlock { public ContainerProps Props { get; set; } = new(); }

    public class ColumnsBlock : PageBlock { public ColumnsProps Props { get; set; } = new(); }

    public class GalleryProps
    {
        public List<ImageRef> Images { get; set; } = [];

        public int Columns { get; set; } = 3;
    }

    public class GalleryBlock : PageBlock { public GalleryProps Props { get; set; } = new(); }

    public class FeatureItem
    {
        public string? Icon { get; set; }

        public string? Title { get; set; }

        public string? Text { get; set; }
    }

    public class FeaturesProps
    {
        public string? Title { get; set; }

        public int Columns { get; set; } = 3;

        public List<FeatureItem> Items { get; set; } = [];
    }

    public class FeaturesBlock : PageBlock { public FeaturesProps Props { get; set; } = new(); }

    public class MapProps
    {
        public string? Title { get; set; }

        public double Lat { get; set; }

        public double Lng { get; set; }

        public int Zoom { get; set; } = 15;

        public string? Url { get; set; }

        public string? EmbedUrl { get; set; }
    }

    public class MapBlock : PageBlock { public MapProps Props { get; set; } = new(); }

    public class VideoEmbedProps
    {
        public string? Title { get; set; }

        public VideoProvider Provider { get; set; } = VideoProvider.Aparat;

        public string? VideoId { get; set; }

        public string? Url { get; set; }

        public string? EmbedUrl { get; set; }
    }

    public class VideoEmbedBlock : PageBlock { public VideoEmbedProps Props { get; set; } = new(); }

    public class ProductListProps
    {
        public string? Title { get; set; }

        public ProductListMode Mode { get; set; } = ProductListMode.Latest;

        public List<int> ProductIds { get; set; } = [];

        public int? CategoryId { get; set; }

        public int Count { get; set; } = 8;

        public List<PageProductCard>? Products { get; set; }
    }

    public class PageProductCard
    {
        public int Id { get; set; }

        public string Name { get; set; } = null!;

        public string Slug { get; set; } = null!;

        public string Type { get; set; } = null!;

        public string? BrandName { get; set; }

        public string? BrandSlug { get; set; }

        public decimal MinPrice { get; set; }

        public decimal MaxPrice { get; set; }

        public bool InStock { get; set; }

        public string? ImageUrl { get; set; }

        public string? ImageAlt { get; set; }
    }

    public class ProductListBlock : PageBlock { public ProductListProps Props { get; set; } = new(); }

    public class CategoryCard
    {
        public int Id { get; set; }

        public string Name { get; set; } = null!;

        public string Slug { get; set; } = null!;

        public string? ImageUrl { get; set; }

        public string? ImageAlt { get; set; }

        public int ProductCount { get; set; }
    }

    public class CategoryListProps
    {
        public string? Title { get; set; }

        public CategoryListMode Mode { get; set; } = CategoryListMode.Roots;

        public List<int> CategoryIds { get; set; } = [];

        public int Count { get; set; } = 6;

        public List<CategoryCard>? Categories { get; set; }
    }

    public class CategoryListBlock : PageBlock { public CategoryListProps Props { get; set; } = new(); }

    public class BlogPostCard
    {
        public int Id { get; set; }

        public string Title { get; set; } = null!;

        public string Slug { get; set; } = null!;

        public string? Summary { get; set; }

        public string? CoverUrl { get; set; }

        public string? CoverAlt { get; set; }

        public string? CategoryName { get; set; }

        public string? CategorySlug { get; set; }

        public DateTime? PublishedAt { get; set; }
    }

    public class BlogPostListProps
    {
        public string? Title { get; set; }

        public BlogPostListMode Mode { get; set; } = BlogPostListMode.Latest;

        public List<int> PostIds { get; set; } = [];

        public int? CategoryId { get; set; }

        public int Count { get; set; } = 6;

        public List<BlogPostCard>? Posts { get; set; }
    }

    public class BlogPostListBlock : PageBlock { public BlogPostListProps Props { get; set; } = new(); }

    public class DividerProps
    {
        public DividerStyle Style { get; set; } = DividerStyle.Line;
    }

    public class DividerBlock : PageBlock { public DividerProps Props { get; set; } = new(); }

    public class SpacerProps
    {
        public SpacerSize Size { get; set; } = SpacerSize.Medium;
    }

    public class SpacerBlock : PageBlock { public SpacerProps Props { get; set; } = new(); }
}
