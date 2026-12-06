# Studio Project

این پروژه یک سامانه‌ی مدیریت نوبت و اطلاع‌رسانی چند-سازمانی (Multi-Tenant) است که با معماری **Clean Architecture** و استفاده از **Domain Events** طراحی شده است. هدف اصلی پروژه مدیریت فرآیندهای رزرو، ارسال پیامک/ایمیل، و یادآوری خودکار برای خانواده‌ها و کاربران است.

---

## ✨ ویژگی‌ها

- **Domain Events:**
  - فقط برای رویدادهای پس از commit (مثل `FailedProjectEvent`) استفاده می‌شود
  - پیامک‌های نوبت و عوامل پروژه داخل همان تراکنش دستور، به‌صورت ردیف `NotificationSchedule` در صف قرار می‌گیرند (`IScheduleNotifications` / `IProjectNotifications`)
  - جداسازی کامل منطق رزرو از منطق ارسال؛ ارسال فقط توسط `MinutelySmsSenderWorker` انجام می‌شود

- **اطلاع‌رسانی (Notifications):**
  - پیامک‌های نوبت: پس از رزرو (فقط وقتی پرداخت بیعانه الزامی است و تاریخ نوبت گذشته نیست)، یادآوری قبل از نوبت (فقط برای نوبت آینده)، تغییر زمان نوبت، قطعی شدن نوبت پس از اولین بیعانه، و متن‌های پیش‌فرض یادآور و لغو پرداخت بیعانه
  - ارسال پیامک فقط بین ساعت ۹ تا ۲۲ انجام می‌شود (در بیلد Debug سرویس ارسال غیرفعال است)
  - ذخیره‌ی وضعیت ارسال (موفق/ناموفق) در دیتابیس
  - پشتیبانی از ارسال به پدر و مادر خانواده بر اساس تنظیمات

- **تنظیم پیام‌های نوبت (به‌ازای موضوع عکاسی):**
  - متن، گیرنده‌ها، فعال/غیرفعال و ساعت یادآوری هر پیام نوبت برای هر `PhotoTopic` جداگانه در `ProjectTypeNotificationTemplate` ذخیره می‌شود (صفحه BasicData)
  - جدول سراسری `NotificationTemplate` برای پیام‌های نوبت استفاده نمی‌شود؛ ردیف صف با `TemplateKey` مشخص می‌شود (مثل `ScheduleTimeChanged`)
  - اگر موضوعی ردیف نداشته باشد، متن‌های پیش‌فرض `ScheduleMessageCatalog` اعمال می‌شود (پیام‌های قابل‌تنظیم غیرفعال‌اند)
  - کلیدها: `ScheduleReminder`، `AfterReservSchedule`، `ScheduleTimeChanged`، `ScheduleFinalized`، `DepositPaymentReminder`، `DepositPaymentExpired`

- **Notification Templates (سراسری):**
  - متن پیام‌های سایر بخش‌ها (فاکتور، تولد، عوامل پروژه، قوانین و ...) از طریق `NotificationTemplate` قابل مدیریت است
  - امکان فعال/غیرفعال کردن Template بدون تغییر کد

- **Multi-Tenant Support:**
  - هر Tenant می‌تواند تنظیمات اختصاصی برای درگاه پرداخت و پیامک داشته باشد
  - انتخاب درگاه پرداخت (زرین‌پال یا نوین) بر اساس تنظیمات Tenant
  - جداسازی کامل داده‌ها و تنظیمات بین Tenantها

---

## 🏗️ معماری پروژه

- **Application Layer:** شامل CommandHandlerها، EventHandlerها، و Interfaceها
- **Domain Layer:** شامل Entities، ValueObjects، و Domain Events
- **Infrastructure Layer:** شامل UnitOfWork، PaymentGatewayها، و سرویس‌های ارسال پیامک
- **Shared Layer:** شامل Extentions و Constants

---

## ⚙️ تکنولوژی‌ها

- **.NET 8 / C#**
- **Entity Framework Core**
- **Clean Architecture**
- **Domain Events & Event Dispatcher**
- **Multi-Tenant System Design**