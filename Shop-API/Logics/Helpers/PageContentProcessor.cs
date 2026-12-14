using Shop_API.Constants;
using Shop_API.DTOs.PageDTOs;
using System.Globalization;
using System.Reflection;
using System.Net.Mail;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Shop_API.Logics.Helpers
{
    public sealed class ProcessedContent
    {
        public string Json { get; init; } = null!;

        public HashSet<Guid> MediaIds { get; } = new();

        public HashSet<int> ProductIds { get; } = new();

        public HashSet<int> CategoryIds { get; } = new();

        public HashSet<int> BlogPostIds { get; } = new();

        public HashSet<int> BlogCategoryIds { get; } = new();
    }

    public static class PageContentProcessor
    {
        public const int MaxBlocks = 100;

        public const int MaxBytes = 256 * 1024;

        public const int MaxLayoutDepth = 3;

        public const int MaxChildren = 20;

        public const int MaxColumnSpan = 12;

        private const int MaxHtmlLength = 20000;

        private static readonly Regex BlockId = new(@"^[A-Za-z0-9_-]{1,40}$", RegexOptions.Compiled);

        private static readonly Regex PhonePattern = new(@"^[0-9\u06F0-\u06F9\u0660-\u0669+\-\s()]{3,30}$", RegexOptions.Compiled);

        private static readonly Regex YoutubeId = new(@"^[A-Za-z0-9_-]{11}$", RegexOptions.Compiled);

        private static readonly Regex AparatId = new(@"^[A-Za-z0-9]{3,20}$", RegexOptions.Compiled);

        public const int MinColumns = 2;

        public const int MaxColumns = 4;

        private static readonly Dictionary<Type, string> TypeNames = typeof(PageBlock)
            .GetCustomAttributes<JsonDerivedTypeAttribute>(false)
            .ToDictionary(a => a.DerivedType, a => (string)a.TypeDiscriminator!);

        public static readonly IReadOnlyList<string> BlockTypes = TypeNames.Values.ToList();

        public static readonly IReadOnlyList<string> LayoutBlockTypes = ["columns", "container"];

        public static readonly IReadOnlyList<string> TopLevelOnlyTypes = ["hero"];

        public static readonly IReadOnlyList<string> NestedBlockTypes = BlockTypes.Where(t => !TopLevelOnlyTypes.Contains(t)).ToList();

        private static readonly Dictionary<Type, string> Labels = new()
        {
            [typeof(HeroBlock)] = "هیرو",
            [typeof(RichTextBlock)] = "متن",
            [typeof(ImageBlock)] = "تصویر",
            [typeof(ImageTextBlock)] = "تصویر و متن",
            [typeof(CtaBlock)] = "فراخوان اقدام",
            [typeof(ContactInfoBlock)] = "اطلاعات تماس",
            [typeof(ContactFormBlock)] = "فرم تماس",
            [typeof(FaqBlock)] = "سؤالات متداول",
            [typeof(ColumnsBlock)] = "ستون‌ها",
            [typeof(ContainerBlock)] = "کانتینر",
            [typeof(GalleryBlock)] = "گالری",
            [typeof(FeaturesBlock)] = "ویژگی‌ها",
            [typeof(MapBlock)] = "نقشه",
            [typeof(VideoEmbedBlock)] = "ویدیو",
            [typeof(ProductListBlock)] = "فهرست محصولات",
            [typeof(CategoryListBlock)] = "فهرست دسته‌بندی‌ها",
            [typeof(BlogPostListBlock)] = "فهرست مقالات",
            [typeof(DividerBlock)] = "جداکننده",
            [typeof(SpacerBlock)] = "فاصله"
        };

        public static readonly JsonSerializerOptions Options = BuildOptions();

        private static JsonSerializerOptions BuildOptions()
        {
            var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
            {
                AllowOutOfOrderMetadataProperties = true,
                UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
                NumberHandling = JsonNumberHandling.Strict
            };

            options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, false));

            return options;
        }

        public static ProcessedContent Process(JsonElement content)
        {
            if (content.ValueKind != JsonValueKind.Object)
            {
                throw new ArgumentException("محتوای صفحه باید یک شیء JSON شامل version و blocks باشد.");
            }

            var raw = content.GetRawText();

            if (Encoding.UTF8.GetByteCount(raw) > MaxBytes)
            {
                throw new ArgumentException($"حجم محتوای صفحه نباید بیشتر از {MaxBytes / 1024} کیلوبایت باشد.");
            }

            PageDocument document;

            try
            {
                document = JsonSerializer.Deserialize<PageDocument>(raw, Options)
                    ?? throw new ArgumentException("ساختار محتوای صفحه معتبر نیست.");
            }
            catch (JsonException)
            {
                throw new ArgumentException("ساختار محتوای صفحه معتبر نیست یا شامل نوع بلوک یا فیلد ناشناخته است.");
            }

            if (document.Version != 1)
            {
                throw new ArgumentException("نسخه‌ی محتوای صفحه (version) باید ۱ باشد.");
            }

            var context = new Context();

            context.ValidateRoot(document);

            var result = new ProcessedContent { Json = JsonSerializer.Serialize(document, Options) };

            result.MediaIds.UnionWith(context.MediaIds);
            result.ProductIds.UnionWith(context.ProductIds);
            result.CategoryIds.UnionWith(context.CategoryIds);
            result.BlogPostIds.UnionWith(context.BlogPostIds);
            result.BlogCategoryIds.UnionWith(context.BlogCategoryIds);

            if (Encoding.UTF8.GetByteCount(result.Json) > MaxBytes)
            {
                throw new ArgumentException($"حجم محتوای صفحه نباید بیشتر از {MaxBytes / 1024} کیلوبایت باشد.");
            }

            return result;
        }

        public static System.Text.Json.Nodes.JsonNode? Normalize(string storedJson)
        {
            var document = JsonSerializer.Deserialize<PageDocument>(storedJson, Options) ?? new PageDocument();

            return JsonSerializer.SerializeToNode(document, Options);
        }

        public static PageDocument ParseStored(string storedJson)
        {
            var document = JsonSerializer.Deserialize<PageDocument>(storedJson, Options) ?? new PageDocument();

            foreach (var block in Flatten(document.Blocks))
            {
                Decorate(block);
            }

            return document;
        }

        public static IEnumerable<PageBlock> AllBlocks(PageDocument document) => Flatten(document.Blocks);

        public static JsonElement ToElement(PageDocument document) => JsonSerializer.SerializeToElement(document, Options);

        public static JsonElement Render(string storedJson) => ToElement(ParseStored(storedJson));

        public static string MediaUrl(Guid id) => $"/api/media/{id}/file";

        private static IEnumerable<PageBlock> Flatten(IEnumerable<PageBlock> blocks)
        {
            foreach (var block in blocks)
            {
                yield return block;

                IEnumerable<PageBlock> children = block switch
                {
                    ColumnsBlock columns => columns.Props.Columns.SelectMany(c => c.Blocks),
                    ContainerBlock container => container.Props.Blocks,
                    _ => []
                };

                foreach (var child in Flatten(children))
                {
                    yield return child;
                }
            }
        }

        private static void FillBackground(BlockStyle? style)
        {
            if (style?.BackgroundImage != null)
            {
                style.BackgroundImage.Url = MediaUrl(style.BackgroundImage.MediaId);
            }
        }

        private static void Decorate(PageBlock block)
        {
            FillBackground(block.Style);

            switch (block)
            {
                case ColumnsBlock b: foreach (var column in b.Props.Columns) { FillBackground(column.Style); } break;
                case HeroBlock b: Fill(b.Props.Image); break;
                case ImageBlock b: Fill(b.Props.Image); break;
                case ImageTextBlock b: Fill(b.Props.Image); break;
                case GalleryBlock b: foreach (var image in b.Props.Images) { Fill(image); } break;
                case MapBlock b: b.Props.EmbedUrl = BuildMapUrl(b.Props.Lat, b.Props.Lng, b.Props.Zoom); break;
                case VideoEmbedBlock b: b.Props.EmbedUrl = BuildVideoUrl(b.Props.Provider, b.Props.VideoId ?? string.Empty); break;
            }
        }

        private static void Fill(ImageRef? image)
        {
            if (image != null)
            {
                image.Url = MediaUrl(image.MediaId);
            }
        }

        public static string BuildMapUrl(double lat, double lng, int zoom)
        {
            var lonSpan = 360d / Math.Pow(2, zoom);

            var latSpan = lonSpan / 2;

            string F(double value) => value.ToString("0.#####", CultureInfo.InvariantCulture);

            var bbox = $"{F(Math.Max(-180, lng - lonSpan))},{F(Math.Max(-85, lat - latSpan))},{F(Math.Min(180, lng + lonSpan))},{F(Math.Min(85, lat + latSpan))}";

            return $"https://www.openstreetmap.org/export/embed.html?bbox={bbox}&layer=mapnik&marker={F(lat)},{F(lng)}";
        }

        public static string BuildVideoUrl(VideoProvider provider, string videoId)
        {
            return provider switch
            {
                VideoProvider.Youtube => $"https://www.youtube-nocookie.com/embed/{videoId}",
                _ => $"https://www.aparat.com/video/video/embed/videohash/{videoId}/vt/frame"
            };
        }

        private sealed class Context
        {
            private readonly HashSet<string> _ids = new(StringComparer.Ordinal);

            private int _count;

            private string _label = string.Empty;

            private int _index;

            public HashSet<Guid> MediaIds { get; } = new();

            public HashSet<int> ProductIds { get; } = new();

            public HashSet<int> CategoryIds { get; } = new();

            public HashSet<int> BlogPostIds { get; } = new();

            public HashSet<int> BlogCategoryIds { get; } = new();

            private ArgumentException Fail(string message) => new(_index > 0 ? $"بلوک شماره {_index} («{_label}»): {message}" : $"«{_label}»: {message}");

            public void ValidateRoot(PageDocument document)
            {
                document.Blocks ??= [];

                if (document.Settings != null)
                {
                    _label = "تنظیمات صفحه";

                    _index = 0;

                    document.Settings.ContentWidth = Token(document.Settings.ContentWidth, EditorOptions.ContentWidth, "عرض محتوا");

                    document.Settings.Background = Token(document.Settings.Background, EditorOptions.Palette, "رنگ پس‌زمینه‌ی صفحه");
                }

                var position = 0;

                foreach (var block in document.Blocks)
                {
                    position++;

                    _index = position;

                    Validate(block, 0);
                }
            }

            private void Validate(PageBlock? block, int depth)
            {
                if (block == null)
                {
                    throw Fail("بلوک خالی است.");
                }

                _label = Labels.TryGetValue(block.GetType(), out var label) ? label : block.GetType().Name;

                if (depth > 0 && TypeNames.TryGetValue(block.GetType(), out var typeName) && !NestedBlockTypes.Contains(typeName))
                {
                    throw Fail("این نوع بلوک را نمی‌توان داخل ستون یا کانتینر قرار داد.");
                }

                if (++_count > MaxBlocks)
                {
                    throw new ArgumentException($"تعداد بلوک‌های صفحه (شامل بلوک‌های داخل ستون) نباید بیشتر از {MaxBlocks} باشد.");
                }

                if (string.IsNullOrWhiteSpace(block.Id))
                {
                    block.Id = "b" + Guid.NewGuid().ToString("N")[..12];
                }

                block.Id = block.Id.Trim();

                if (!BlockId.IsMatch(block.Id))
                {
                    throw Fail("شناسه‌ی بلوک (id) معتبر نیست.");
                }

                if (!_ids.Add(block.Id))
                {
                    throw Fail("شناسه‌ی بلوک (id) تکراری است.");
                }

                switch (block)
                {
                    case HeroBlock b: Hero(b.Props ?? throw Fail("props الزامی است.")); break;
                    case RichTextBlock b: b.Props ??= new(); b.Props.Html = Html(b.Props.Html, "متن", true); break;
                    case ImageBlock b: Image(b.Props ?? throw Fail("props الزامی است.")); break;
                    case ImageTextBlock b: ImageText(b.Props ?? throw Fail("props الزامی است.")); break;
                    case CtaBlock b: Cta(b.Props ?? throw Fail("props الزامی است.")); break;
                    case ContactInfoBlock b: ContactInfo(b.Props ?? throw Fail("props الزامی است.")); break;
                    case ContactFormBlock b: ContactForm(b.Props ?? throw Fail("props الزامی است.")); break;
                    case FaqBlock b: Faq(b.Props ?? throw Fail("props الزامی است.")); break;
                    case ColumnsBlock b: Columns(b.Props ?? throw Fail("props الزامی است."), depth); break;
                    case ContainerBlock b: Container(b.Props ?? throw Fail("props الزامی است."), depth); break;
                    case GalleryBlock b: Gallery(b.Props ?? throw Fail("props الزامی است.")); break;
                    case FeaturesBlock b: Features(b.Props ?? throw Fail("props الزامی است.")); break;
                    case MapBlock b: Map(b.Props ?? throw Fail("props الزامی است.")); break;
                    case VideoEmbedBlock b: Video(b.Props ?? throw Fail("props الزامی است.")); break;
                    case ProductListBlock b: Products(b.Props ?? throw Fail("props الزامی است.")); break;
                    case CategoryListBlock b: Categories(b.Props ?? throw Fail("props الزامی است.")); break;
                    case BlogPostListBlock b: BlogPosts(b.Props ?? throw Fail("props الزامی است.")); break;
                    case DividerBlock b: b.Props ??= new(); break;
                    case SpacerBlock b: b.Props ??= new(); break;
                    default: throw Fail("نوع بلوک پشتیبانی نمی‌شود.");
                }

                block.Style = Style(block.Style, true);

                Responsive(block.Responsive, block is ContainerBlock);
            }

            private string? Token(string? value, IReadOnlyList<string> allowed, string field)
            {
                var text = value?.Trim().ToLowerInvariant();

                if (string.IsNullOrEmpty(text))
                {
                    return null;
                }

                return allowed.Contains(text) ? text : throw Fail($"مقدار «{field}» مجاز نیست.");
            }

            private static readonly Regex SizePattern = new(@"^(\d{1,4})(px|%|rem|vh)$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

            private string? EnumToken(string? value, IReadOnlyList<string> allowed, string field)
            {
                var text = value?.Trim();

                if (string.IsNullOrEmpty(text))
                {
                    return null;
                }

                return allowed.FirstOrDefault(a => string.Equals(a, text, StringComparison.OrdinalIgnoreCase)) ?? throw Fail($"مقدار «{field}» مجاز نیست.");
            }

            private string? Size(string? value, string field, bool allowToken = false)
            {
                var text = value?.Trim().ToLowerInvariant();

                if (string.IsNullOrEmpty(text))
                {
                    return null;
                }

                if (text == "auto")
                {
                    return text;
                }

                if (allowToken && EditorOptions.ContentWidth.Contains(text))
                {
                    return text;
                }

                var match = SizePattern.Match(text);

                if (!match.Success)
                {
                    throw Fail($"مقدار «{field}» معتبر نیست. فقط auto، درصد، px، rem و vh مجاز است.");
                }

                var number = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);

                var max = match.Groups[2].Value switch { "%" => 100, "vh" => 100, "rem" => 150, _ => 3000 };

                if (number > max)
                {
                    throw Fail($"مقدار «{field}» از حد مجاز بیشتر است.");
                }

                return text;
            }

            private double? Factor(double? value, string field)
            {
                if (value == null)
                {
                    return null;
                }

                if (double.IsNaN(value.Value) || double.IsInfinity(value.Value) || value < 0 || value > EditorOptions.MaxFlexFactor)
                {
                    throw Fail($"مقدار «{field}» باید عددی بین ۰ و {EditorOptions.MaxFlexFactor} باشد.");
                }

                return value;
            }

            private LayoutSettings LayoutFields(LayoutSettings l)
            {
                l.Direction = EnumToken(l.Direction, EditorOptions.Direction, "جهت چیدمان");
                l.Wrap = EnumToken(l.Wrap, EditorOptions.Wrap, "شکستن المان‌ها");
                l.JustifyContent = EnumToken(l.JustifyContent, EditorOptions.JustifyContent, "توزیع افقی");
                l.AlignItems = EnumToken(l.AlignItems, EditorOptions.AlignItems, "تراز عمودی");
                l.AlignContent = EnumToken(l.AlignContent, EditorOptions.AlignContent, "توزیع ردیف‌ها");
                l.Gap = Token(l.Gap, EditorOptions.Spacing, "فاصله");
                l.RowGap = Token(l.RowGap, EditorOptions.Spacing, "فاصله‌ی ردیف‌ها");
                l.ColumnGap = Token(l.ColumnGap, EditorOptions.Spacing, "فاصله‌ی ستون‌ها");

                return l;
            }

            private SpacingBox? Box(SpacingBox? box, string field)
            {
                if (box == null)
                {
                    return null;
                }

                box.Top = Token(box.Top, EditorOptions.Spacing, field);
                box.Bottom = Token(box.Bottom, EditorOptions.Spacing, field);
                box.Start = Token(box.Start, EditorOptions.Spacing, field);
                box.End = Token(box.End, EditorOptions.Spacing, field);

                return box;
            }

            private BlockStyle? Style(BlockStyle? style, bool allowImage)
            {
                if (style == null)
                {
                    return null;
                }

                style.TextColor = Token(style.TextColor, EditorOptions.Palette, "رنگ متن");
                style.Background = Token(style.Background, EditorOptions.Palette, "رنگ پس‌زمینه");
                style.BackgroundOverlay = Token(style.BackgroundOverlay, EditorOptions.Overlay, "پوشش پس‌زمینه");
                style.Padding = Box(style.Padding, "فاصله‌ی داخلی");
                style.Margin = Box(style.Margin, "حاشیه");
                style.BorderWidth = Token(style.BorderWidth, EditorOptions.BorderWidth, "ضخامت کادر");
                style.BorderColor = Token(style.BorderColor, EditorOptions.Palette, "رنگ کادر");
                style.BorderStyle = Token(style.BorderStyle, EditorOptions.BorderStyle, "نوع کادر");
                style.Radius = Token(style.Radius, EditorOptions.Radius, "گوشه‌ها");
                style.Shadow = Token(style.Shadow, EditorOptions.Shadow, "سایه");
                style.TextAlign = Token(style.TextAlign, EditorOptions.TextAlign, "تراز متن");
                style.MaxWidth = Size(style.MaxWidth, "حداکثر عرض", true);
                style.Width = Size(style.Width, "عرض");
                style.Height = Size(style.Height, "ارتفاع");
                style.MinWidth = Size(style.MinWidth, "حداقل عرض");
                style.MinHeight = Size(style.MinHeight, "حداقل ارتفاع");
                style.MaxHeight = Size(style.MaxHeight, "حداکثر ارتفاع");
                style.FlexBasis = Size(style.FlexBasis, "اندازه‌ی پایه");
                style.FlexGrow = Factor(style.FlexGrow, "رشد");
                style.FlexShrink = Factor(style.FlexShrink, "جمع‌شدن");
                style.AlignSelf = EnumToken(style.AlignSelf, EditorOptions.AlignSelf, "تراز مستقل");

                if (style.Order is < -EditorOptions.MaxOrder or > EditorOptions.MaxOrder)
                {
                    throw Fail($"ترتیب نمایش باید بین {-EditorOptions.MaxOrder} تا {EditorOptions.MaxOrder} باشد.");
                }

                if (style.BackgroundImage != null)
                {
                    if (!allowImage)
                    {
                        throw Fail("تصویر پس‌زمینه در تنظیمات واکنش‌گرا مجاز نیست.");
                    }

                    if (style.BackgroundImage.MediaId == Guid.Empty)
                    {
                        throw Fail("تصویر پس‌زمینه معتبر نیست.");
                    }

                    style.BackgroundImage.Url = null;

                    MediaIds.Add(style.BackgroundImage.MediaId);
                }

                return style;
            }

            private void Responsive(ResponsiveSettings? settings, bool allowLayout)
            {
                if (settings == null)
                {
                    return;
                }

                foreach (var device in new[] { settings.Mobile, settings.Tablet, settings.Desktop })
                {
                    if (device != null)
                    {
                        device.Style = Style(device.Style, false);

                        if (device.Layout != null)
                        {
                            if (!allowLayout)
                            {
                                throw Fail("تنظیمات چیدمان واکنش‌گرا فقط برای کانتینر مجاز است.");
                            }

                            LayoutFields(device.Layout);
                        }
                    }
                }

                if (settings.Mobile?.Hidden == true && settings.Tablet?.Hidden == true && settings.Desktop?.Hidden == true)
                {
                    throw Fail("بلوک نمی‌تواند در هر سه دستگاه پنهان باشد.");
                }
            }

            private void Children(List<PageBlock> blocks, int depth)
            {
                if (blocks.Count > MaxChildren)
                {
                    throw Fail($"هر ناحیه حداکثر {MaxChildren} بلوک می‌تواند داشته باشد.");
                }

                var parentIndex = _index;

                var parentLabel = _label;

                foreach (var child in blocks)
                {
                    Validate(child, depth);

                    _index = parentIndex;

                    _label = parentLabel;
                }
            }

            private void EnsureLayoutDepth(int depth)
            {
                if (depth >= MaxLayoutDepth)
                {
                    throw Fail($"عمق تودرتویی ستون و کانتینر نباید بیشتر از {MaxLayoutDepth} سطح باشد.");
                }
            }

            private void Container(ContainerProps p, int depth)
            {
                EnsureLayoutDepth(depth);

                p.MaxWidth = Size(p.MaxWidth, "عرض کانتینر", true);
                p.MinHeight = Size(p.MinHeight, "حداقل ارتفاع کانتینر");

                var layout = LayoutFields(new LayoutSettings { Direction = p.Direction, Wrap = p.Wrap, JustifyContent = p.JustifyContent, AlignItems = p.AlignItems, AlignContent = p.AlignContent, Gap = p.Gap, RowGap = p.RowGap, ColumnGap = p.ColumnGap });

                p.Direction = layout.Direction;
                p.Wrap = layout.Wrap;
                p.JustifyContent = layout.JustifyContent;
                p.AlignItems = layout.AlignItems;
                p.AlignContent = layout.AlignContent;
                p.Gap = layout.Gap;
                p.RowGap = layout.RowGap;
                p.ColumnGap = layout.ColumnGap;

                p.Blocks ??= [];

                Children(p.Blocks, depth + 1);
            }

            private void CheckSpans(IEnumerable<int?> values, string field)
            {
                var list = values.ToList();

                if (list.All(v => v == null))
                {
                    return;
                }

                if (list.Any(v => v == null))
                {
                    throw Fail($"{field} را برای همه‌ی ستون‌ها تعیین کنید یا برای هیچ‌کدام.");
                }

                if (list.Any(v => v is < 1 or > MaxColumnSpan))
                {
                    throw Fail($"{field} باید بین ۱ تا {MaxColumnSpan} باشد.");
                }

                if (list.Sum(v => v!.Value) > MaxColumnSpan)
                {
                    throw Fail($"جمع {field} نباید بیشتر از {MaxColumnSpan} باشد.");
                }
            }

            private string? Text(string? value, int max, string field, bool required = false, bool multiline = false)
            {
                var text = value?.Trim() ?? string.Empty;

                if (text.Any(c => char.IsControl(c) && !(multiline && (c == '\n' || c == '\r'))))
                {
                    throw Fail($"فیلد «{field}» شامل نویسه‌ی غیرمجاز است.");
                }

                if (text.Length == 0)
                {
                    return required ? throw Fail($"فیلد «{field}» الزامی است.") : null;
                }

                if (text.Length > max)
                {
                    throw Fail($"فیلد «{field}» نباید بیشتر از {max} نویسه باشد.");
                }

                return text;
            }

            private string? Url(string? value, string field, bool required = false)
            {
                var text = value?.Trim() ?? string.Empty;

                if (text.Length == 0)
                {
                    return required ? throw Fail($"فیلد «{field}» الزامی است.") : null;
                }

                if (text.Length > 500 || text.Any(c => char.IsControl(c) || char.IsWhiteSpace(c) || c == '\\'))
                {
                    throw Fail($"نشانی «{field}» معتبر نیست.");
                }

                var relative = text.StartsWith('/') && !text.StartsWith("//");

                var secure = Uri.TryCreate(text, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps && !string.IsNullOrEmpty(uri.Host);

                if (!relative && !secure)
                {
                    throw Fail($"نشانی «{field}» باید با https:// یا / شروع شود.");
                }

                return text;
            }

            private string? Html(string? value, string field, bool required)
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    return required ? throw Fail($"فیلد «{field}» الزامی است.") : null;
                }

                if (value.Length > MaxHtmlLength * 2)
                {
                    throw Fail($"فیلد «{field}» بیش از حد طولانی است.");
                }

                string clean;

                try
                {
                    clean = HtmlContentSanitizer.Clean(value);
                }
                catch (ArgumentException exception)
                {
                    throw Fail(exception.Message);
                }

                if (clean.Length > MaxHtmlLength)
                {
                    throw Fail($"فیلد «{field}» نباید بیشتر از {MaxHtmlLength} نویسه (پس از پاک‌سازی) باشد.");
                }

                if (required && !HtmlContentSanitizer.HasVisibleContent(clean))
                {
                    throw Fail($"فیلد «{field}» الزامی است.");
                }

                foreach (var id in HtmlContentSanitizer.ExtractMediaIds(clean))
                {
                    MediaIds.Add(id);
                }

                return clean;
            }

            private ImageRef Image(ImageRef? image, string field = "تصویر")
            {
                if (image == null || image.MediaId == Guid.Empty)
                {
                    throw Fail($"{field} الزامی است.");
                }

                image.Alt = Text(image.Alt, 200, "متن جایگزین تصویر (alt)", true);

                image.Url = null;

                MediaIds.Add(image.MediaId);

                return image;
            }

            private ButtonProps? Button(ButtonProps? button, bool required)
            {
                if (button == null || (string.IsNullOrWhiteSpace(button.Label) && string.IsNullOrWhiteSpace(button.Url)))
                {
                    return required ? throw Fail("دکمه الزامی است.") : null;
                }

                button.Label = Text(button.Label, 60, "عنوان دکمه", true);

                button.Url = Url(button.Url, "نشانی دکمه", true);

                return button;
            }

            private string Palette(string? token)
            {
                var value = string.IsNullOrWhiteSpace(token) ? "none" : token.Trim();

                return EditorOptions.Palette.Contains(value) ? value : throw Fail("رنگ انتخاب‌شده در پالت سایت وجود ندارد.");
            }

            private void Hero(HeroProps p)
            {
                p.Title = Text(p.Title, 150, "عنوان", true);
                p.Subtitle = Text(p.Subtitle, 300, "زیرعنوان", false, true);
                p.Button = Button(p.Button, false);

                if (p.Image != null)
                {
                    Image(p.Image);
                }
            }

            private void Image(ImageProps p)
            {
                Image(p.Image);
                p.Caption = Text(p.Caption, 200, "کپشن");
                p.LinkUrl = Url(p.LinkUrl, "نشانی پیوند");
            }

            private void ImageText(ImageTextProps p)
            {
                Image(p.Image);
                p.Html = Html(p.Html, "متن", true);
                p.Button = Button(p.Button, false);
            }

            private void Cta(CtaProps p)
            {
                p.Title = Text(p.Title, 150, "عنوان", true);
                p.Text = Text(p.Text, 400, "متن", false, true);
                p.Button = Button(p.Button, true);
                p.Background = Palette(p.Background);
            }

            private void ContactInfo(ContactInfoProps p)
            {
                p.Title = Text(p.Title, 100, "عنوان");
                p.Address = Text(p.Address, 300, "آدرس", false, true);
                p.WorkingHours = Text(p.WorkingHours, 200, "ساعت کاری", false, true);

                p.Phones ??= [];

                if (p.Phones.Count > 5)
                {
                    throw Fail("حداکثر ۵ شماره تلفن مجاز است.");
                }

                p.Phones = p.Phones.Select(x => Text(x, 30, "تلفن", true)!).ToList();

                if (p.Phones.Any(x => !PhonePattern.IsMatch(x)))
                {
                    throw Fail("شماره تلفن معتبر نیست.");
                }

                var email = Text(p.Email, 150, "ایمیل");

                if (email != null)
                {
                    try
                    {
                        var parsed = new MailAddress(email);

                        if (parsed.Address != email || !parsed.Host.Contains('.'))
                        {
                            throw new FormatException();
                        }
                    }
                    catch (FormatException)
                    {
                        throw Fail("ایمیل معتبر نیست.");
                    }
                }

                p.Email = email;

                if (p.Address == null && p.Phones.Count == 0 && p.Email == null && p.WorkingHours == null)
                {
                    throw Fail("حداقل یکی از فیلدهای آدرس، تلفن، ایمیل یا ساعت کاری را پر کنید.");
                }
            }

            private void ContactForm(ContactFormProps p)
            {
                p.Title = Text(p.Title, 100, "عنوان");
                p.Description = Text(p.Description, 300, "توضیح", false, true);
                p.SubmitLabel = Text(p.SubmitLabel, 40, "عنوان دکمه‌ی ارسال") ?? "ارسال پیام";
                p.SuccessMessage = Text(p.SuccessMessage, 200, "پیام موفقیت") ?? "پیام شما با موفقیت ارسال شد.";
            }

            private void Faq(FaqProps p)
            {
                p.Title = Text(p.Title, 100, "عنوان");

                p.Items ??= [];

                if (p.Items.Count is < 1 or > 30)
                {
                    throw Fail("تعداد پرسش‌ها باید بین ۱ تا ۳۰ باشد.");
                }

                foreach (var item in p.Items)
                {
                    item.Question = Text(item.Question, 200, "پرسش", true);
                    item.Answer = Text(item.Answer, 2000, "پاسخ", true, true);
                }
            }

            private void Columns(ColumnsProps p, int depth)
            {
                EnsureLayoutDepth(depth);

                p.Columns ??= [];

                if (p.Columns.Count < MinColumns || p.Columns.Count > MaxColumns)
                {
                    throw Fail($"تعداد ستون‌ها باید بین {MinColumns} تا {MaxColumns} باشد.");
                }

                p.Gap = Token(p.Gap, EditorOptions.Spacing, "فاصله‌ی بین ستون‌ها");
                p.MaxWidth = Token(p.MaxWidth, EditorOptions.ContentWidth, "عرض ستون‌ها");
                p.StackOn = Token(p.StackOn, EditorOptions.StackOn, "نقطه‌ی زیرهم‌شدن ستون‌ها") ?? "mobile";
                p.VerticalAlign = Token(p.VerticalAlign, EditorOptions.VerticalAlign, "تراز عمودی ستون‌ها");

                CheckSpans(p.Columns.Select(c => c.Span), "عرض ستون‌ها در دسکتاپ");
                CheckSpans(p.Columns.Select(c => c.TabletSpan), "عرض ستون‌ها در تبلت");
                CheckSpans(p.Columns.Select(c => c.MobileSpan), "عرض ستون‌ها در موبایل");

                foreach (var column in p.Columns)
                {
                    column.Style = Style(column.Style, true);

                    column.Blocks ??= [];

                    Children(column.Blocks, depth + 1);
                }
            }

            private int Columns(int value, string field)
            {
                return value is < 2 or > 4 ? throw Fail($"{field} باید بین ۲ تا ۴ باشد.") : value;
            }

            private void Gallery(GalleryProps p)
            {
                p.Columns = Columns(p.Columns, "تعداد ستون‌های گالری");

                p.Images ??= [];

                if (p.Images.Count is < 1 or > 24)
                {
                    throw Fail("تعداد تصاویر گالری باید بین ۱ تا ۲۴ باشد.");
                }

                foreach (var image in p.Images)
                {
                    Image(image);
                }
            }

            private void Features(FeaturesProps p)
            {
                p.Title = Text(p.Title, 100, "عنوان");
                p.Columns = Columns(p.Columns, "تعداد ستون‌ها");

                p.Items ??= [];

                if (p.Items.Count is < 1 or > 12)
                {
                    throw Fail("تعداد ویژگی‌ها باید بین ۱ تا ۱۲ باشد.");
                }

                foreach (var item in p.Items)
                {
                    item.Icon = item.Icon?.Trim();

                    if (item.Icon == null || !EditorOptions.Icons.Contains(item.Icon))
                    {
                        throw Fail("آیکن انتخاب‌شده مجاز نیست.");
                    }

                    item.Title = Text(item.Title, 80, "عنوان ویژگی", true);
                    item.Text = Text(item.Text, 300, "توضیح ویژگی", false, true);
                }
            }

            private void Map(MapProps p)
            {
                p.Title = Text(p.Title, 100, "عنوان");

                if (!string.IsNullOrWhiteSpace(p.Url))
                {
                    if (!EmbedUrlParser.TryParseMap(p.Url.Trim(), out var lat, out var lng, out var zoom))
                    {
                        throw Fail("نشانی نقشه معتبر نیست. فقط لینک https از OpenStreetMap یا Google Maps که شامل مختصات باشد مجاز است.");
                    }

                    p.Lat = lat;

                    p.Lng = lng;

                    if (zoom.HasValue)
                    {
                        p.Zoom = zoom.Value;
                    }
                }

                p.Url = null;

                if (double.IsNaN(p.Lat) || double.IsNaN(p.Lng) || p.Lat is < -90 or > 90 || p.Lng is < -180 or > 180)
                {
                    throw Fail("مختصات نقشه معتبر نیست.");
                }

                if (p.Zoom is < 1 or > 19)
                {
                    throw Fail("بزرگ‌نمایی نقشه باید بین ۱ تا ۱۹ باشد.");
                }

                p.EmbedUrl = null;
            }

            private void Video(VideoEmbedProps p)
            {
                p.Title = Text(p.Title, 100, "عنوان");

                if (!string.IsNullOrWhiteSpace(p.Url))
                {
                    if (!EmbedUrlParser.TryParseVideo(p.Url.Trim(), out var provider, out var parsedId))
                    {
                        throw Fail("نشانی ویدیو معتبر نیست. فقط لینک https از آپارات یا یوتیوب مجاز است.");
                    }

                    p.Provider = provider;

                    p.VideoId = parsedId;
                }

                p.Url = null;

                var id = p.VideoId?.Trim() ?? string.Empty;

                var valid = p.Provider == VideoProvider.Youtube ? YoutubeId.IsMatch(id) : AparatId.IsMatch(id);

                if (!valid)
                {
                    throw Fail("شناسه‌ی ویدیو معتبر نیست.");
                }

                p.VideoId = id;

                p.EmbedUrl = null;
            }

            private void Categories(CategoryListProps p)
            {
                p.Title = Text(p.Title, 100, "عنوان");

                p.Categories = null;

                if (p.Count is < 1 or > 24)
                {
                    throw Fail("تعداد دسته‌بندی‌ها باید بین ۱ تا ۲۴ باشد.");
                }

                p.CategoryIds = (p.CategoryIds ?? []).Distinct().ToList();

                if (p.Mode == CategoryListMode.Featured)
                {
                    if (p.CategoryIds.Count is < 1 or > 24)
                    {
                        throw Fail("برای حالت منتخب، ۱ تا ۲۴ دسته‌بندی انتخاب کنید.");
                    }

                    CategoryIds.UnionWith(p.CategoryIds);
                }
                else
                {
                    p.CategoryIds = [];
                }
            }

            private void BlogPosts(BlogPostListProps p)
            {
                p.Title = Text(p.Title, 100, "عنوان");

                p.Posts = null;

                if (p.Count is < 1 or > 24)
                {
                    throw Fail("تعداد مقاله‌ها باید بین ۱ تا ۲۴ باشد.");
                }

                p.PostIds = (p.PostIds ?? []).Distinct().ToList();

                if (p.Mode == BlogPostListMode.Featured)
                {
                    if (p.PostIds.Count is < 1 or > 24)
                    {
                        throw Fail("برای حالت منتخب، ۱ تا ۲۴ مقاله انتخاب کنید.");
                    }

                    BlogPostIds.UnionWith(p.PostIds);

                    p.CategoryId = null;
                }
                else if (p.Mode == BlogPostListMode.Category)
                {
                    if (p.CategoryId is null or <= 0)
                    {
                        throw Fail("برای حالت دسته‌بندی، یک دسته‌بندی وبلاگ انتخاب کنید.");
                    }

                    BlogCategoryIds.Add(p.CategoryId.Value);

                    p.PostIds = [];
                }
                else
                {
                    p.PostIds = [];

                    p.CategoryId = null;
                }
            }

            private void Products(ProductListProps p)
            {
                p.Title = Text(p.Title, 100, "عنوان");

                p.Products = null;

                if (p.Count is < 1 or > 24)
                {
                    throw Fail("تعداد محصولات باید بین ۱ تا ۲۴ باشد.");
                }

                p.ProductIds = (p.ProductIds ?? []).Distinct().ToList();

                if (p.Mode == ProductListMode.Featured)
                {
                    if (p.ProductIds.Count is < 1 or > 24)
                    {
                        throw Fail("برای حالت منتخب، ۱ تا ۲۴ محصول انتخاب کنید.");
                    }

                    ProductIds.UnionWith(p.ProductIds);

                    p.CategoryId = null;
                }
                else if (p.Mode == ProductListMode.Category)
                {
                    if (p.CategoryId is null or <= 0)
                    {
                        throw Fail("برای حالت دسته‌بندی، یک دسته‌بندی انتخاب کنید.");
                    }

                    CategoryIds.Add(p.CategoryId.Value);

                    p.ProductIds = [];
                }
                else
                {
                    p.ProductIds = [];

                    p.CategoryId = null;
                }
            }
        }
    }
}
