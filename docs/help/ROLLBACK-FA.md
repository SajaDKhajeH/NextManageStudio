# بازگردانی کامل سیستم راهنما (Rollback)

این سند می‌گوید چگونه **همهٔ** سیستم راهنما (آموزش‌ها، دکمهٔ «راهنما»، مرکز راهنما، مدیریت آموزش‌ها، جدول‌های پایگاه‌داده و API) را حذف کنید.
همهٔ تغییرات روی شاخهٔ **`feature/help-system`** در هر دو مخزن (`frontend` و `backend`) هستند و روی `main` و `stage` چیزی commit نشده است.

> هشدار: حذف جدول‌ها، متن آموزش‌ها، نسخه‌ها و تصویرهای بارگذاری‌شده را برای همیشه پاک می‌کند. قبل از شروع از پایگاه‌داده بک‌آپ بگیرید و در صفحهٔ «مدیریت آموزش‌ها» گزینهٔ «خروجی JSON» را بزنید.

## ترتیب درست

1. بک‌آپ پایگاه‌داده + خروجی JSON آموزش‌ها.
2. (مرحلهٔ ۱) برگرداندن پایگاه‌داده، **پیش از** حذف فایل‌های migration از کد.
3. (مرحلهٔ ۲) برگرداندن کد با git و دیپلوی بک‌اند، سپس فرانت‌اند.
4. (مرحلهٔ ۳) حذف دستی فایل‌های باقی‌مانده روی سرور فرانت‌اند.

## مرحلهٔ ۱ — پایگاه‌داده

سه migration به ترتیب ساخته شده‌اند: `20261219053311_Help_20261219_Tutorials`، `20261219054815_Help_20261219_Audience` و `20261219060401_ReleaseNotes_20261219_HelpDrawer`. migration قبل از آن‌ها `20261218043641_ReleaseNotes_20261218_MaintenanceScreen` است.

### روش الف — دستور EF (برای پایگاه‌دادهٔ توسعه/آزمایشی)

از پوشهٔ `backend`، در حالی‌که هنوز روی شاخهٔ `feature/help-system` هستید (فایل‌های migration باید موجود باشند):

```powershell
dotnet ef database update 20261218043641_ReleaseNotes_20261218_MaintenanceScreen `
  --project Studio.Infrastructure.Persistence --startup-project Studio.Api
```

این دستور `Down` را اجرا می‌کند: ستون `Audience` و سه جدول `base.HelpImage`، `base.HelpPageVersion`، `base.HelpPage` حذف می‌شوند. **توجه:** `Down` مربوط به migration یادداشت انتشار خالی است، پس یادداشت «راهنمای جدید هر صفحه» می‌ماند؛ برای حذف آن از اسکریپت SQL پایین (بخش ۲) استفاده کنید.

برای محیط عملیاتی بهتر است اسکریپت بسازید، بخوانید و دستی اجرا کنید:

```powershell
dotnet ef migrations script 20261219060401_ReleaseNotes_20261219_HelpDrawer 20261218043641_ReleaseNotes_20261218_MaintenanceScreen `
  --project Studio.Infrastructure.Persistence --startup-project Studio.Api -o help-rollback-ef.sql
```

### روش ب — اسکریپت SQL جداگانه (فقط جدول‌های راهنما)

فایل `backend/docs/help/Help_ROLLBACK_DropHelpTables.manual.sql` فقط این‌ها را حذف می‌کند: `base.HelpImage`، `base.HelpPageVersion`، `base.HelpPage`، یادداشت انتشار راهنما و سه ردیف `__EFMigrationsHistory` مربوط. هیچ جدول دیگری را لمس نمی‌کند. **این اسکریپت جزو هیچ migration نیست و خودکار اجرا نمی‌شود**؛ آن را با SSMS روی هر پایگاه‌داده جداگانه و پس از بک‌آپ اجرا کنید. چند بار اجرا کردنش بی‌خطر است. (روش الف و ب را با هم اجرا نکنید؛ یکی کافی است.)

پس از اجرا بررسی کنید: `SELECT name FROM sys.tables WHERE name LIKE 'Help%'` نباید ردیفی بدهد.

## مرحلهٔ ۲ — برگرداندن کد با git

هر مخزن (`frontend` و `backend`) جداگانه است و باید جداگانه برگردانده شود.

اگر شاخه هنوز merge **نشده** است، کافی است آن را رها کنید یا حذف کنید (`main`/`stage` دست‌نخورده‌اند):

```powershell
git checkout stage
git branch -D feature/help-system
```

اگر شاخه با **merge commit** وارد `main`/`stage` شده است:

```powershell
git revert -m 1 <هش merge commit>
```

اگر با **fast-forward یا squash** وارد شده است (یک یا چند commit):

```powershell
git revert <هش commit>            # یا بازه: git revert <اولین>^..<آخرین>
```

سپس push و دیپلوی: **اول بک‌اند، بعد فرانت‌اند**. (برگرداندن کد بک‌اند فایل‌های migration را حذف می‌کند؛ چون جدول‌ها را قبلاً حذف کرده‌اید، مشکلی پیش نمی‌آید. اگر برعکس اول کد را برگردانید، همان اسکریپت SQL بخش ب هنوز کار می‌کند.)

## مرحلهٔ ۳ — فایل‌های باقی‌مانده روی سرور فرانت‌اند

CI فایل حذف‌شده را از سرور پاک نمی‌کند. پس از دیپلوی دستی این‌ها را حذف کنید:

- `Help.aspx`
- `Panels/Admin/HelpAdmin.aspx`
- `Panels/Admin/TenantCRM/help-admin.js` و `help-admin.css`
- `assets/js/components/studio-help.js` و `assets/css/components/studio-help.css`
- `assets/js/studio-v3/help-center-v3.js`
- پوشهٔ `assets/help/`

با برگرداندن git، فایل قدیمی `assets/js/components/mahya-page-guides.js` و دکمهٔ راهنمای قدیمی (پنجرهٔ مودال) دوباره برمی‌گردند و صفات `data-help-target` از صفحه‌ها برداشته می‌شوند. اگر فقط می‌خواهید راهنما را **موقتاً** از دید کاربران بردارید بدون حذف داده، کافی است در «مدیریت آموزش‌ها» آموزش‌ها را از حالت منتشرشده خارج کنید یا فرانت‌اند را برگردانید و جدول‌ها را نگه دارید.

## بعد از بازگردانی

- `dotnet build` و `dotnet test` در `backend` و `aspnet_compiler` در `frontend` را اجرا کنید.
- در `TaskList.md` هر دو مخزن ردیف‌های `FE-HELP-*` و `BE-HELP-*` را به‌روز کنید.