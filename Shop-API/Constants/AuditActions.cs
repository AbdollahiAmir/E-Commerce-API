namespace Shop_API.Constants
{
    public static class AuditActions
    {
        public const string UserRegister = "user.register";
        public const string UserProfile = "user.profile";
        public const string UserPassword = "user.password";
        public const string UserEdit = "user.edit";
        public const string UserActivate = "user.activate";
        public const string UserDeactivate = "user.deactivate";
        public const string UserRoles = "user.roles";
        public const string SessionRevoke = "session.revoke";
        public const string SessionRevokeAll = "session.revoke-all";
        public const string RoleCreate = "role.create";
        public const string RoleEdit = "role.edit";
        public const string RoleDelete = "role.delete";

        public static readonly IReadOnlyDictionary<string, string> DisplayNames = new Dictionary<string, string>
        {
            [UserRegister] = "ثبت‌نام کاربر",
            [UserProfile] = "ویرایش پروفایل توسط خود کاربر",
            [UserPassword] = "تغییر رمز عبور",
            [UserEdit] = "ویرایش کاربر توسط مدیر",
            [UserActivate] = "فعال‌سازی کاربر",
            [UserDeactivate] = "غیرفعال‌سازی کاربر",
            [UserRoles] = "تغییر نقش‌های کاربر",
            [SessionRevoke] = "ابطال نشست",
            [SessionRevokeAll] = "ابطال همه‌ی نشست‌های کاربر",
            [RoleCreate] = "ایجاد نقش",
            [RoleEdit] = "ویرایش نقش",
            [RoleDelete] = "حذف نقش"
        };
    }
}
