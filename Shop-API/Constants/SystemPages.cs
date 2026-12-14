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
        public static readonly IReadOnlyList<SystemPageDefinition> All =
        [
            new("home", "صفحه اصلی", 0, () => new PageDocument
            {
                Blocks =
                [
                    new HeroBlock { Id = "home-hero", Props = new HeroProps { Title = "به فروشگاه ما خوش آمدید", Subtitle = "جدیدترین محصولات را ببینید" } },
                    new ProductListBlock { Id = "home-latest", Props = new ProductListProps { Title = "جدیدترین محصولات", Mode = ProductListMode.Latest, Count = 8 } }
                ]
            }),
            new("about", "درباره ما", 10, () => new PageDocument
            {
                Blocks =
                [
                    new HeroBlock { Id = "about-hero", Props = new HeroProps { Title = "درباره ما", Subtitle = "با ما بیشتر آشنا شوید" } },
                    new RichTextBlock { Id = "about-body", Props = new RichTextProps { Html = "<p>متن این صفحه را از بخش مدیریت صفحه‌ها ویرایش کنید.</p>" } }
                ]
            }),
            new("contact", "تماس با ما", 20, () => new PageDocument
            {
                Blocks =
                [
                    new RichTextBlock { Id = "contact-intro", Props = new RichTextProps { Html = "<p>برای ارتباط با ما فرم زیر را تکمیل کنید.</p>" } },
                    new ContactFormBlock { Id = "contact-form", Props = new ContactFormProps { Title = "ارسال پیام", SubmitLabel = "ارسال پیام", SuccessMessage = "پیام شما با موفقیت ارسال شد." } }
                ]
            })
        ];
    }
}
