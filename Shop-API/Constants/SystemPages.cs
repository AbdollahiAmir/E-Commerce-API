using Shop_API.DTOs.PageDTOs;
using Shop_API.Logics.Helpers;
using System.Text.Json;

namespace Shop_API.Constants
{
    public sealed record SystemPageDefinition(string Slug, string Title, int Order, Func<PageDocument> BuildContent)
    {
        public string ContentJson() => JsonSerializer.Serialize(BuildContent(), PageContentProcessor.Options);
    }

    public static class SystemPages
    {
        private static ButtonProps Button(string label, string url) => new() { Label = label, Url = url };

        public static readonly IReadOnlyList<SystemPageDefinition> All =
        [
            new("home", "صفحه اصلی", 0, () => new PageDocument
            {
                Blocks =
                [
                    new HeroBlock { Id = "home-hero", Props = new HeroProps { Title = "به فروشگاه ما خوش آمدید", Subtitle = "جدیدترین و بهترین محصولات را از اینجا بخرید", Button = Button("مشاهده محصولات", "/products") } },
                    new CategoryListBlock { Id = "home-categories", Props = new CategoryListProps { Title = "دسته‌بندی‌های منتخب", Mode = CategoryListMode.Roots, Count = 6 } },
                    new ProductListBlock { Id = "home-latest", Props = new ProductListProps { Title = "محصولات جدید", Mode = ProductListMode.Latest, Count = 8 } },
                    new CtaBlock { Id = "home-banner", Props = new CtaProps { Title = "پیشنهادهای ویژه", Text = "از تخفیف‌ها و محصولات تازه‌رسیده جا نمانید.", Button = Button("خرید کنید", "/products"), Background = "accent" } },
                    new RichTextBlock { Id = "home-about", Props = new RichTextProps { Html = "<p>این متن را از بخش مدیریت صفحه‌ها ویرایش کنید.</p>" } },
                    new BlogPostListBlock { Id = "home-blog", Props = new BlogPostListProps { Title = "تازه‌ترین مقالات", Mode = BlogPostListMode.Latest, Count = 3 } },
                    new CtaBlock { Id = "home-cta", Props = new CtaProps { Title = "آماده‌ی خرید هستید؟", Text = "همین حالا محصول مورد نظرتان را انتخاب کنید.", Button = Button("رفتن به فروشگاه", "/products"), Background = "primary" } }
                ]
            }),
            new("products", "محصولات", 10, () => new PageDocument
            {
                Blocks =
                [
                    new HeroBlock { Id = "products-hero", Props = new HeroProps { Title = "محصولات", Subtitle = "همه‌ی محصولات فروشگاه" } },
                    new RichTextBlock { Id = "products-intro", Props = new RichTextProps { Html = "<p>توضیحات این صفحه را از بخش مدیریت صفحه‌ها ویرایش کنید.</p>" } }
                ]
            }),
            new("blog", "بلاگ", 20, () => new PageDocument
            {
                Blocks =
                [
                    new HeroBlock { Id = "blog-hero", Props = new HeroProps { Title = "وبلاگ", Subtitle = "مقاله‌ها و اخبار فروشگاه" } },
                    new RichTextBlock { Id = "blog-intro", Props = new RichTextProps { Html = "<p>معرفی وبلاگ را از بخش مدیریت صفحه‌ها ویرایش کنید.</p>" } }
                ]
            })
        ];

        public static readonly IReadOnlyList<string> Released = ["about", "contact"];
    }
}
