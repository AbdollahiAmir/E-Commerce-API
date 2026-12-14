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

## دو نوع صفحه (`capabilities.editor`)

**۱. صفحه‌های سیستمی** (`home`، `products`، `blog`؛ `kind = "locked"`، `editor = "structured"`): ساختار آن‌ها در فرانت کدنویسی شده و بلوک‌هایشان با Seed ساخته می‌شود. فقط محتوای بلوک‌ها (متن، HTML، تصویر، لینک، دکمه، آیتم‌ها، تنظیمات منبع داده‌ی بلوک‌های پویا) و سئو قابل تغییر است. شناسه، نوع، ترتیب و تعداد بلوک‌ها، `style`، `responsive`، تنظیمات Flex و props چیدمانی تغییر نمی‌کنند. در صورت تغییر ساختار پاسخ `403` برمی‌گردد. Slug تغییر نمی‌کند، حذف و لغو انتشار هم مجاز نیست (`403`). ذخیره با `PUT api/admin/pages/{id}` (یا `PUT api/admin/pages/{id}/content`) و `rowVersion`.

**۲. صفحه‌های عادی** (`kind = "builder"`، `editor = "richText"`): ادمین آن‌ها را می‌سازد و فقط با ویرایشگر متن/کد وارد می‌کند، مثل وبلاگ. محتوا باید دقیقاً یک بلوک `richText` باشد (یا خالی):
```json
{ "title": "قوانین", "slug": "rules", "content": { "version": 1, "blocks": [ { "id": "b1", "type": "richText", "props": { "html": "<div class=\"box\"><h2>عنوان</h2><p>متن</p></div>" } } ] } }
```
هر چیز غیر از این → `400`. HTML ورودی با همان sanitizer وبلاگ پاک‌سازی می‌شود (اسکریپت، iframe و رویدادها حذف می‌شوند). فرانت در خروجی عمومی `content.blocks[0].props.html` را داخل یک `div` نمایش می‌دهد. `canAddBlocks`، `canMoveBlocks`، `canEditStyles` و `canEditLayout` برای این صفحه‌ها `false` است. صفحه‌های قدیمی با محتوای چندبلوکی همچنان نمایش داده می‌شوند، ولی ذخیره‌ی بعدی باید با یک بلوک richText باشد.

```json
"capabilities": { "editor": "structured", "canEditContent": true, "canEditSeo": true, "canAddBlocks": false, "canDeleteBlocks": false, "canMoveBlocks": false,
                  "canEditStyles": false, "canEditLayout": false, "canEditSlug": false, "canDelete": false, "canUnpublish": false }
```

- خواندن عمومی: `GET api/pages/{slug}` برای همه، از جمله `home`، `products` و `blog`.
- پیش‌نمایش (`POST api/admin/pages/preview`) همین قواعد را بر اساس Slug اعمال می‌کند.
- منطق لیست محصولات و فیلترها و سبد خرید و لیست مقاله‌ها در فرانت و APIهای فعلی می‌ماند.

## بلوک‌های پویا (داده هنگام نمایش از سرویس‌ها خوانده می‌شود)
| type | props ورودی | خروجی اضافه |
|---|---|---|
| `productList` | `title`، `mode` (`latest` / `featured` / `category`)، `productIds`، `categoryId`، `count` (۱ تا ۲۴) | `products` |
| `categoryList` | `title`، `mode` (`roots` / `featured`)، `categoryIds`، `count` (۱ تا ۲۴) | `categories` (id، name، slug، imageUrl، imageAlt، productCount) |
| `blogPostList` | `title`، `mode` (`latest` / `featured` / `category`)، `postIds`، `categoryId` (دسته‌ی وبلاگ)، `count` (۱ تا ۲۴) | `posts` (id، title، slug، summary، coverUrl، coverAlt، categoryName، categorySlug، publishedAt) |

فیلدهای خروجی (`products`، `categories`، `posts`) را فرانت نمی‌فرستد و در JSON ذخیره نمی‌شوند. محصول و مقاله‌ی غیرفعال یا منتشرنشده در خروجی عمومی نمی‌آید. پیش‌نمایش (`POST api/admin/pages/preview`) دقیقاً همین رندر را برای محتوای ذخیره‌نشده انجام می‌دهد.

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
