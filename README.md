# Studio Project

این پروژه یک سامانه‌ی مدیریت نوبت و اطلاع‌رسانی چند-سازمانی (Multi-Tenant) است که با معماری **Clean Architecture** و استفاده از **Domain Events** طراحی شده است. هدف اصلی پروژه مدیریت فرآیندهای رزرو، ارسال پیامک/ایمیل، و یادآوری خودکار برای خانواده‌ها و کاربران است.

---

## ✨ ویژگی‌ها

- **Domain Events:**
  - بعد از ثبت نوبت، رویداد `CreateScheduleEvent` تولید می‌شود
  - EventHandler مسئول پردازش پیام‌ها و یادآوری‌هاست
  - جداسازی کامل منطق رزرو از منطق اطلاع‌رسانی

- **اطلاع‌رسانی (Notifications):**
  - ارسال پیامک تأیید بعد از رزرو
  - ارسال پیامک یادآوری قبل از نوبت (بر اساس Template و تنظیمات Tenant)
  - ذخیره‌ی وضعیت ارسال (موفق/ناموفق) در دیتابیس
  - پشتیبانی از ارسال به پدر و مادر خانواده بر اساس تنظیمات

- **Notification Templates:**
  - متن پیام‌ها و شرایط ارسال از طریق Template قابل مدیریت هستند
  - امکان فعال/غیرفعال کردن Template بدون تغییر کد
  - پشتیبانی از کلیدهای مختلف مثل `AfterReservScheduleKey` و `ScheduleReminder`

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