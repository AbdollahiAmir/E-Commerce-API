namespace Shop_API.Constants
{
    public sealed record PermissionInfo(string Key, string DisplayName, string Group, bool AdminOnly = false);

    public static class Permissions
    {
        public const string ClaimType = "permission";

        public static class Media
        {
            public const string Manage = "media.manage";
        }

        public static class Security
        {
            public const string View = "security.view";

            public const string Sessions = "security.sessions";
        }

        public static class Files
        {
            public const string Manage = "files.manage";
        }

        public static class Brands
        {
            public const string Manage = "brands.manage";
        }

        public static class Categories
        {
            public const string Manage = "categories.manage";
        }

        public static class Products
        {
            public const string View = "products.view";
            public const string Create = "products.create";
            public const string Edit = "products.edit";
            public const string Activate = "products.activate";
            public const string Delete = "products.delete";
        }

        public static class Shipping
        {
            public const string Manage = "shipping.manage";
        }

        public static class Orders
        {
            public const string View = "orders.view";
            public const string Manage = "orders.manage";
        }

        public static class Blog
        {
            public const string Write = "blog.write";
            public const string Publish = "blog.publish";
            public const string Delete = "blog.delete";
            public const string ManageAll = "blog.manage_all";
            public const string Categories = "blog.categories.manage";
            public const string Comments = "blog.comments.moderate";
        }

        public static class Discounts
        {
            public const string View = "discounts.view";
            public const string Manage = "discounts.manage";
        }

        public static class Reports
        {
            public const string Profit = "reports.profit";
        }

        public static class Settings
        {
            public const string Manage = "settings.manage";
        }

        public static class Seo
        {
            public const string Manage = "seo.manage";
        }

        public static class Pages
        {
            public const string View = "pages.view";
            public const string Manage = "pages.manage";
        }

        public static class Contact
        {
            public const string View = "contact.view";
            public const string Manage = "contact.manage";
        }

        public static class Users
        {
            public const string View = "users.view";
            public const string Manage = "users.manage";
        }

        public const string MediaPicker =
            Media.Manage + "|" + Products.Create + "|" + Products.Edit + "|" + Brands.Manage + "|" +
            Categories.Manage + "|" + Blog.Write + "|" + Settings.Manage + "|" + Seo.Manage;

        public const string FilePicker = Files.Manage + "|" + Products.Create + "|" + Products.Edit;

        public const string BrandRead = Brands.Manage + "|" + Products.View + "|" + Seo.Manage;

        public const string CategoryRead = Categories.Manage + "|" + Products.View + "|" + Seo.Manage;

        public const string ProductRead = Products.View + "|" + Discounts.Manage + "|" + Blog.Write + "|" + Seo.Manage;

        public const string BlogAny = Blog.Write + "|" + Blog.Publish + "|" + Blog.Delete + "|" + Blog.ManageAll + "|" + Seo.Manage;

        public const string BlogTaxonomyRead = BlogAny + "|" + Blog.Categories;

        public const string SeoRead =
            Seo.Manage + "|" + Products.View + "|" + Brands.Manage + "|" + Categories.Manage + "|" +
            Blog.Write + "|" + Blog.Publish + "|" + Blog.Delete + "|" + Blog.ManageAll + "|" + Blog.Categories;

        private static readonly IReadOnlyDictionary<string, string[]> ImpliedBy = new Dictionary<string, string[]>
        {
            [Products.View] = [Products.Create, Products.Edit, Products.Activate, Products.Delete, Seo.Manage],
            [Products.Edit] = [Products.Create],
            [Orders.View] = [Orders.Manage],
            [Discounts.View] = [Discounts.Manage],
            [Users.View] = [Users.Manage],
            [Security.View] = [Security.Sessions],
            [Pages.View] = [Pages.Manage],
            [Contact.View] = [Contact.Manage]
        };

        public static bool IsSatisfied(ICollection<string> held, string required)
        {
            foreach (var option in required.Split('|', StringSplitOptions.RemoveEmptyEntries))
            {
                if (held.Contains(option))
                {
                    return true;
                }

                if (ImpliedBy.TryGetValue(option, out var implying) && implying.Any(held.Contains))
                {
                    return true;
                }
            }

            return false;
        }

        public static bool Covers(ICollection<string> held, IEnumerable<string> required)
        {
            return required.All(key => IsSatisfied(held, key));
        }

        public static bool IsStrictlyAbove(ICollection<string> actor, ICollection<string> target)
        {
            return Covers(actor, target) && !Covers(target, actor);
        }

        public static readonly IReadOnlyList<PermissionInfo> All =
        [
            new(Media.Manage, "مدیریت کامل مدیاسنتر (مشاهده، آپلود و حذف)", "رسانه"),

            new(Security.View, "مشاهده‌ی تاریخچه‌ی تغییرات، ورودها و نشست‌های فعال", "امنیت"),

            new(Security.Sessions, "ابطال نشست‌های فعال کاربران", "امنیت"),

            new(Files.Manage, "مدیریت کامل فایل‌منیجر (مشاهده، آپلود، ویرایش و حذف)", "فایل"),

            new(Brands.Manage, "مدیریت برندها (ایجاد، ویرایش، حذف)", "برند"),

            new(Categories.Manage, "مدیریت دسته‌بندی‌ها (ایجاد، ویرایش، حذف)", "دسته‌بندی"),

            new(Products.View, "مشاهده‌ی محصولات", "محصول"),
            new(Products.Create, "ایجاد محصول، نوع محصول و ویژگی (شامل ویرایش)", "محصول"),
            new(Products.Edit, "ویرایش محصول، نوع محصول، ویژگی، تصاویر و موجودی", "محصول"),
            new(Products.Activate, "فعال و غیرفعال کردن محصول، نوع محصول و ویژگی", "محصول"),
            new(Products.Delete, "حذف محصول، نوع محصول و ویژگی", "محصول"),

            new(Shipping.Manage, "مدیریت استان‌ها، شهرها و هزینه‌ی ارسال", "ارسال"),

            new(Orders.View, "مشاهده‌ی سفارش‌ها و مرجوعی‌ها", "سفارش"),
            new(Orders.Manage, "مدیریت سفارش‌ها، مرجوعی‌ها و بازگشت وجه (شامل مشاهده)", "سفارش"),

            new(Blog.Write, "نوشتن و ویرایش مطالب خود در بلاگ", "بلاگ"),
            new(Blog.Publish, "انتشار و لغو انتشار مطالب بلاگ", "بلاگ"),
            new(Blog.Delete, "حذف، بازیابی و حذف دائمی مطالب بلاگ", "بلاگ"),
            new(Blog.ManageAll, "دسترسی به مطالب همه‌ی نویسندگان", "بلاگ"),
            new(Blog.Categories, "مدیریت دسته‌بندی‌ها و تگ‌های بلاگ", "بلاگ"),
            new(Blog.Comments, "بررسی، تأیید و حذف نظرات بلاگ", "بلاگ"),

            new(Discounts.View, "مشاهده‌ی کدهای تخفیف", "کد تخفیف"),
            new(Discounts.Manage, "مدیریت کدهای تخفیف (شامل مشاهده)", "کد تخفیف"),

            new(Reports.Profit, "مشاهده‌ی سود، قیمت تمام‌شده و ارزش انبار در گزارش‌ها", "گزارش‌ها"),

            new(Settings.Manage, "مدیریت تنظیمات سایت", "تنظیمات", true),

            new(Seo.Manage, "مدیریت سئو (مشاهده‌ی همه‌ی محتوا و ویرایش فقط فیلدهای سئو)", "سئو"),

            new(Pages.View, "مشاهده‌ی صفحه‌های سفارشی", "صفحه‌ساز"),
            new(Pages.Manage, "مدیریت صفحه‌های سفارشی (ساخت، ویرایش، انتشار و حذف؛ شامل مشاهده)", "صفحه‌ساز"),

            new(Contact.View, "مشاهده‌ی پیام‌های فرم تماس", "پیام‌های تماس"),
            new(Contact.Manage, "مدیریت پیام‌های فرم تماس (علامت‌گذاری و حذف؛ شامل مشاهده)", "پیام‌های تماس"),

            new(Users.View, "مشاهده‌ی کاربران", "کاربران و نقش‌ها"),
            new(Users.Manage, "مدیریت کاربران و نقش‌ها (شامل مشاهده)", "کاربران و نقش‌ها")
        ];
    }
}
