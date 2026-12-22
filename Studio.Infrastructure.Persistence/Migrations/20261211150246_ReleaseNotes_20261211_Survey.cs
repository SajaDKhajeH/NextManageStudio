using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261211_Survey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 11),
                (ReleaseNoteCategory.Feature, "نظرسنجی", "نظرسنجی رضایت مشتری با لینک پیامکی",
                    "از منوی «نظرسنجی» می‌توانید برای هر وضعیت پروژه (مثلاً «عکاسی انجام شد» یا «تحویل شد») یک پرسشنامه و یک قانون بسازید. بعد از تغییر وضعیت پروژه، یک پیامک با لینک اختصاصی برای مادر یا پدر ارسال می‌شود و مشتری بدون ورود به سیستم نظرش را ثبت می‌کند. می‌توانید تأخیر ارسال، ارسال خودکار یا با تأیید منشی، یادآوری و مدت اعتبار لینک را تنظیم کنید."),
                (ReleaseNoteCategory.Feature, "نظرسنجی", "پیگیری خودکار نظرهای کم‌امتیاز",
                    "اگر مشتری امتیاز کلی پایین بدهد، به‌صورت خودکار یک پرونده در بخش پیگیری‌ها برای مسئول تعیین‌شده باز می‌شود. گزارش پاسخ‌ها و وضعیت دعوت‌نامه‌ها در داشبورد نظرسنجی دیده می‌شود. نظرسنجی را از «تنظیمات» یا از صفحه تنظیمات نظرسنجی می‌توانید روشن یا خاموش کنید؛ استودیوهای جدید به‌طور پیش‌فرض خاموش هستند."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
