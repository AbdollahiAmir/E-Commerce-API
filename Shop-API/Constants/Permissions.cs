namespace Shop_API.Constants
{
    public sealed record PermissionInfo(string Key, string DisplayName, string Group);

    public static class Permissions
    {
        public const string ClaimType = "permission";

        public static class Media
        {
            public const string View = "media.view";
            public const string Upload = "media.upload";
            public const string Delete = "media.delete";
        }

        public static class Brands
        {
            public const string View = "brands.view";
            public const string Create = "brands.create";
            public const string Edit = "brands.edit";
            public const string Delete = "brands.delete";
        }

        public static class Categories
        {
            public const string View = "categories.view";
            public const string Create = "categories.create";
            public const string Edit = "categories.edit";
            public const string Delete = "categories.delete";
        }

        public static class Attributes
        {
            public const string View = "attributes.view";
            public const string Create = "attributes.create";
            public const string Edit = "attributes.edit";
            public const string Delete = "attributes.delete";
        }

        public static class Products
        {
            public const string View = "products.view";
            public const string Create = "products.create";
            public const string Edit = "products.edit";
            public const string Delete = "products.delete";
        }

        public static class Variants
        {
            public const string View = "variants.view";
            public const string Create = "variants.create";
            public const string Edit = "variants.edit";
            public const string Delete = "variants.delete";
        }

        public static class Shipping
        {
            public const string View = "shipping.view";
            public const string Manage = "shipping.manage";
        }

        public static class Orders
        {
            public const string View = "orders.view";
            public const string Manage = "orders.manage";
        }

        public static class Blog
        {
            public const string View = "blog.view";
            public const string Create = "blog.create";
            public const string Edit = "blog.edit";
            public const string Publish = "blog.publish";
            public const string Delete = "blog.delete";
            public const string ManageAll = "blog.manage_all";
            public const string Categories = "blog.categories.manage";
            public const string Comments = "blog.comments.moderate";
        }

        public static class Discounts
        {
            public const string View = "discounts.view";
            public const string Create = "discounts.create";
            public const string Edit = "discounts.edit";
            public const string Delete = "discounts.delete";
        }

        public static class Settings
        {
            public const string View = "settings.view";
            public const string Manage = "settings.manage";
        }

        public static class Roles
        {
            public const string View = "roles.view";
            public const string Manage = "roles.manage";
        }

        public static class Users
        {
            public const string View = "users.view";
            public const string Manage = "users.manage";
        }

        public static readonly IReadOnlyList<PermissionInfo> All =
        [
            new(Media.View, "مشاهده‌ی رسانه‌ها", "رسانه"),
            new(Media.Upload, "آپلود رسانه", "رسانه"),
            new(Media.Delete, "حذف رسانه", "رسانه"),

            new(Brands.View, "مشاهده‌ی برندها", "برند"),
            new(Brands.Create, "ایجاد برند", "برند"),
            new(Brands.Edit, "ویرایش برند", "برند"),
            new(Brands.Delete, "حذف برند", "برند"),

            new(Categories.View, "مشاهده‌ی دسته‌بندی‌ها", "دسته‌بندی"),
            new(Categories.Create, "ایجاد دسته‌بندی", "دسته‌بندی"),
            new(Categories.Edit, "ویرایش دسته‌بندی", "دسته‌بندی"),
            new(Categories.Delete, "حذف دسته‌بندی", "دسته‌بندی"),

            new(Attributes.View, "مشاهده‌ی ویژگی‌ها", "ویژگی"),
            new(Attributes.Create, "ایجاد ویژگی", "ویژگی"),
            new(Attributes.Edit, "ویرایش ویژگی", "ویژگی"),
            new(Attributes.Delete, "حذف ویژگی", "ویژگی"),

            new(Products.View, "مشاهده‌ی محصولات", "محصول"),
            new(Products.Create, "ایجاد محصول", "محصول"),
            new(Products.Edit, "ویرایش محصول و تصاویر آن", "محصول"),
            new(Products.Delete, "حذف محصول", "محصول"),

            new(Variants.View, "مشاهده‌ی انواع محصول", "نوع محصول"),
            new(Variants.Create, "ایجاد نوع محصول", "نوع محصول"),
            new(Variants.Edit, "ویرایش نوع محصول و تصاویر آن", "نوع محصول"),
            new(Variants.Delete, "حذف نوع محصول", "نوع محصول"),

            new(Shipping.View, "مشاهده‌ی استان‌ها و شهرها", "ارسال"),
            new(Shipping.Manage, "مدیریت استان‌ها، شهرها و هزینه‌ی ارسال", "ارسال"),

            new(Orders.View, "مشاهده‌ی سفارش‌ها", "سفارش"),
            new(Orders.Manage, "مدیریت سفارش‌ها و بازگشت وجه", "سفارش"),

            new(Blog.View, "مشاهده‌ی مطالب بلاگ", "بلاگ"),
            new(Blog.Create, "نوشتن مطلب جدید در بلاگ", "بلاگ"),
            new(Blog.Edit, "ویرایش مطالب خود در بلاگ", "بلاگ"),
            new(Blog.Publish, "انتشار و لغو انتشار مطالب خود در بلاگ", "بلاگ"),
            new(Blog.Delete, "حذف مطالب خود در بلاگ (انتقال به سطل زباله، بازیابی و حذف دائمی)", "بلاگ"),
            new(Blog.ManageAll, "ویرایش، انتشار و حذف مطالب همه‌ی نویسندگان", "بلاگ"),
            new(Blog.Categories, "مدیریت دسته‌بندی‌ها و تگ‌های بلاگ", "بلاگ"),
            new(Blog.Comments, "بررسی، تأیید و حذف نظرات بلاگ", "بلاگ"),

            new(Discounts.View, "مشاهده‌ی کدهای تخفیف", "کد تخفیف"),
            new(Discounts.Create, "ایجاد کد تخفیف", "کد تخفیف"),
            new(Discounts.Edit, "ویرایش و فعال یا غیرفعال کردن کد تخفیف", "کد تخفیف"),
            new(Discounts.Delete, "حذف کد تخفیف", "کد تخفیف"),

            new(Settings.View, "مشاهده‌ی تنظیمات", "تنظیمات"),
            new(Settings.Manage, "تغییر تنظیمات", "تنظیمات"),

            new(Roles.View, "مشاهده‌ی نقش‌ها", "نقش‌ها"),
            new(Roles.Manage, "مدیریت نقش‌ها", "نقش‌ها"),

            new(Users.View, "مشاهده‌ی کاربران", "کاربران"),
            new(Users.Manage, "مدیریت کاربران", "کاربران")
        ];
    }
}