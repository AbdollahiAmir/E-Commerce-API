# افزودن بلوک جدید به صفحه‌ساز (بک‌اند)

۱. در `DTOs/PageDTOs/PageBlocks.cs` یک کلاس props و یک کلاس بلوک (ارث‌بری از `PageBlock` با ویژگی `Props`) بسازید.

۲. روی `PageBlock` یک `[JsonDerivedType(typeof(XBlock), "x")]` اضافه کنید. مقدار discriminator همان `type` در JSON است.

۳. در `Logics/Helpers/PageContentProcessor.cs`:
   - نام نوع را به `BlockTypes` و برچسب فارسی را به `Labels` اضافه کنید.
   - یک `case` در `Context.Validate` و یک متد اعتبارسنجی بنویسید (متن با `Text`، نشانی با `Url`، HTML با `Html`، تصویر با `Image`، رنگ با `Palette`).
   - اگر بلوک فیلد محاسبه‌شده دارد (مثل `Url` یا `EmbedUrl`)، آن را در اعتبارسنجی `null` و در `Decorate` پر کنید.
   - اگر بلوک به محصول، دسته‌بندی یا رسانه ارجاع می‌دهد، شناسه‌ها را در `ProductIds`، `CategoryIds` و `MediaIds` جمع کنید.


۴. نوع جدید را در `BlockRegistry` فرانت (برچسب، schema، کامپوننت) ثبت کنید. فهرست `blockTypes` از `GET api/pages-info/config` قابل دریافت است.
