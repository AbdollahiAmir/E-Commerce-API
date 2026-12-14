# افزودن بلوک جدید به صفحه‌ساز (بک‌اند)

۱. در `DTOs/PageDTOs/PageBlocks.cs` یک کلاس props و یک کلاس بلوک (ارث‌بری از `PageBlock` با ویژگی `Props`) بسازید.

۲. روی `PageBlock` یک `[JsonDerivedType(typeof(XBlock), "x")]` اضافه کنید. مقدار discriminator همان `type` در JSON است.

۳. در `Logics/Helpers/PageContentProcessor.cs`:
   - نام نوع را به `BlockTypes` و برچسب فارسی را به `Labels` اضافه کنید.
   - یک `case` در `Context.Validate` و یک متد اعتبارسنجی بنویسید (متن با `Text`، نشانی با `Url`، HTML با `Html`، تصویر با `Image`، رنگ با `Palette`).
   - اگر بلوک فیلد محاسبه‌شده دارد (مثل `Url` یا `EmbedUrl`)، آن را در اعتبارسنجی `null` و در `Decorate` پر کنید.
   - اگر بلوک به محصول، دسته‌بندی یا رسانه ارجاع می‌دهد، شناسه‌ها را در `ProductIds`، `CategoryIds` و `MediaIds` جمع کنید.


۴. نوع جدید را در `BlockRegistry` فرانت (برچسب، schema، کامپوننت) ثبت کنید. فهرست `blockTypes` از `GET api/pages-info/config` قابل دریافت است.

## چیدمان، استایل و واکنش‌گرایی

- بلوک‌های `columns` و `container` می‌توانند هر بلوکی را در خود داشته باشند. حداکثر عمق تودرتویی چیدمان ۳ سطح، حداکثر ۲۰ بلوک در هر ناحیه و ۱۰۰ بلوک در کل صفحه است (`MaxLayoutDepth` و `MaxChildren` در `PageContentProcessor`).
- هر بلوک می‌تواند `style` و `responsive` داشته باشد. مقدارها فقط توکن هستند و CSS خام پذیرفته نمی‌شود. فهرست توکن‌ها از `EditorOptions` می‌آید و در `GET api/pages-info/config` (فیلد `styleTokens`) برای فرانت در دسترس است.
- `responsive.mobile|tablet|desktop` شامل `hidden` و یک `style` جزئی است (بدون تصویر پس‌زمینه).
- ستون‌ها `span` (از ۱۲)، `tabletSpan` و `mobileSpan` دارند. اگر برای یک دستگاه مقدار بدهید، باید برای همه‌ی ستون‌ها بدهید و جمع آن‌ها بیشتر از ۱۲ نشود.
- `settings.contentWidth` و `settings.background` در ریشه‌ی سند، عرض کلی و پس‌زمینه‌ی صفحه را تعیین می‌کنند.
- فیلدهای `style`، `responsive` و `settings` اختیاری‌اند و صفحه‌های قبلی بدون تغییر معتبر می‌مانند.
