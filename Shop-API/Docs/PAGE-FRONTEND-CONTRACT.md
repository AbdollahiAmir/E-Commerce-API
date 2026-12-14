# قرارداد API صفحه‌ساز برای فرانت

همه‌ی مسیرها زیر `api/admin/pages` هستند. مشاهده: `pages.view`، تغییر: `pages.manage`.

| کار | متد و مسیر |
|---|---|
| لیست یکپارچه | `GET api/admin/pages?page=&pageSize=&search=&status=draft|published&kind=builder|locked` |
| جزئیات (Builder و Locked) | `GET api/admin/pages/{id}` |
| ساخت صفحه‌ی Builder | `POST api/admin/pages` |
| ذخیره‌ی صفحه‌ی Builder | `PUT api/admin/pages/{id}` (با `rowVersion`) |
| ذخیره‌ی محتوای صفحه‌ی Locked | `PUT api/admin/pages/{id}/content` (با `rowVersion`) |
| انتشار / لغو انتشار | `POST api/admin/pages/{id}/publish` و `/unpublish` |
| حذف (فقط Builder) | `DELETE api/admin/pages/{id}` |
| پیش‌نمایش بدون ذخیره | `POST api/admin/pages/preview` |
| گزینه‌ها و محدودیت‌ها | `GET api/admin/pages/config` |

## تشخیص صفحه‌ی سیستمی
`kind = "locked"` (و `isSystem = true`) یعنی صفحه‌ی سیستمی. صفحه‌های `home`، `about` و `contact` هنگام اجرای برنامه به‌صورت پیش‌نویس ساخته می‌شوند و شناسه و نشانی‌شان ثابت می‌ماند. Slug آن‌ها تغییر نمی‌کند و حذف نمی‌شوند. هر صفحه‌ای که `kind = "builder"` باشد کاملاً قابل ساخت، ویرایش و حذف است.

## نمونه‌ی لیست
```json
{
  "items": [
    { "id": 1, "slug": "home", "title": "صفحه اصلی", "status": "draft", "kind": "locked", "isSystem": true,
      "capabilities": { "canEditContent": true, "canAddBlocks": false, "canDeleteBlocks": false, "canMoveBlocks": false,
                        "canEditStyles": false, "canEditLayout": false, "canEditSlug": false, "canDelete": false },
      "showInHeader": false, "showInFooter": false, "menuOrder": 0 },
    { "id": 9, "slug": "faq", "title": "سوالات", "status": "published", "kind": "builder", "isSystem": false,
      "capabilities": { "canEditContent": true, "canAddBlocks": true, "canDeleteBlocks": true, "canMoveBlocks": true,
                        "canEditStyles": true, "canEditLayout": true, "canEditSlug": true, "canDelete": true } }
  ],
  "page": 1, "pageSize": 20, "totalCount": 2
}
```

## صفحه‌ی Locked
- جزئیات همان `GET api/admin/pages/{id}` است و `content` ساختار کامل بلوک‌ها را دارد.
- ذخیره: `PUT api/admin/pages/{id}/content`
```json
{ "rowVersion": "AAAAAAAAB9E=", "seoTitle": null, "seoDescription": null, "ogImageMediaId": null, "content": { "version": 1, "blocks": [ ... ] } }
```
- قابل تغییر: متن، HTML، تصویر، لینک، دکمه، آیتم‌های FAQ/ویژگی‌ها/گالری، تلفن‌ها، آدرس، نقشه و ویدیو، تنظیمات منبع لیست محصول، و فیلدهای سئو.
- غیرقابل تغییر: شناسه و نوع و ترتیب بلوک‌ها، افزودن/حذف بلوک، `style`، `responsive`، تنظیمات Flex کانتینر، تعداد و `span` ستون‌ها، و props چیدمانی (`align`، `imageSide`، `background`، `columns` در features و gallery، `showPhone`، `showSubject`، `style` جداکننده، `size` فاصله‌گذار).
- اگر ساختار تغییر کند: `403` با پیام «ساختار، ترتیب، استایل و چیدمان صفحه‌های ثابت قابل تغییر نیست.»
- `PUT api/admin/pages/{id}` روی صفحه‌ی Locked → `403`. `DELETE` روی Locked → `403`. `PUT .../content` روی صفحه‌ی Builder → `409`.
- اعتبارسنجی محتوا مثل صفحه‌های Builder است (sanitize، لینک امن، رسانه).

## نمونه‌ی ساختار Flex
```json
{
  "id": "c1", "type": "container",
  "style": { "width": "100%", "maxWidth": "wide", "flexGrow": 1, "flexShrink": 0, "flexBasis": "50%", "alignSelf": "center", "order": 2, "minHeight": "20rem" },
  "responsive": {
    "mobile": { "hidden": false, "style": { "width": "100%" }, "layout": { "direction": "column", "gap": "sm" } },
    "tablet": { "layout": { "direction": "row", "wrap": "wrap", "columnGap": "md", "rowGap": "sm" } },
    "desktop": { "style": { "maxWidth": "full" } }
  },
  "props": { "direction": "row", "wrap": "wrap", "justifyContent": "spaceBetween", "alignItems": "center", "alignContent": "stretch",
             "gap": "md", "rowGap": "sm", "columnGap": "lg", "maxWidth": "wide", "minHeight": "10rem", "blocks": [ ] }
}
```

## مقدارهای مجاز
- `direction`: row، column، rowReverse، columnReverse
- `wrap`: nowrap، wrap، wrapReverse
- `justifyContent`: start، center، end، spaceBetween، spaceAround، spaceEvenly
- `alignItems`: start، center، end، stretch، baseline
- `alignContent`: start، center، end، spaceBetween، spaceAround، stretch
- `alignSelf`: auto، start، center، end، stretch، baseline
- `gap` و `rowGap` و `columnGap`: none، xs، sm، md، lg، xl
- اندازه‌ها (`width`، `height`، `min/max...`، `flexBasis`): `auto` یا عدد با واحد px (تا ۳۰۰۰)، % (تا ۱۰۰)، rem (تا ۱۵۰)، vh (تا ۱۰۰). `maxWidth` توکن‌های narrow، normal، wide، full را هم می‌پذیرد.
- `flexGrow` و `flexShrink`: ۰ تا ۱۲. `order`: ‑۵۰ تا ۵۰.
- `layout` در `responsive` فقط روی کانتینر مجاز است.
- همه‌ی گزینه‌ها در `GET api/admin/pages/config` زیر `styleTokens` هم آمده‌اند.
